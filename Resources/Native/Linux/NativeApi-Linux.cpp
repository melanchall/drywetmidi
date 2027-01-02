#include <alsa/asoundlib.h>
#include <pthread.h>
#include <sched.h>
#include <poll.h>
#include <unistd.h>
#include <time.h>
#include <sys/epoll.h>
#include <sys/eventfd.h>
#include <sys/timerfd.h>
#include <atomic>
#include <algorithm>
#include <deque>
#include <vector>
#include <map>
#include <string>
#include <unordered_map>
#include <utility>
#include <mutex>
#include <new>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <cerrno>

#include "../Common/NativeApi-Constants.h"

#define API_EXPORT extern "C" __attribute__((visibility("default")))

/* ================================
   Common
================================ */

API_EXPORT OS_TYPE GetOsType()
{
    return OS_TYPE_LINUX;
}

API_EXPORT void FreeBuffer(const char* buffer)
{
    delete[] buffer;
}

const char* CloneCString(const char* value)
{
    if (value == nullptr)
        return nullptr;

    auto length = std::strlen(value);
    char* copy = new char[length + 1];
    std::memcpy(copy, value, length + 1);
    return copy;
}

uint64_t GetCurrentTimestampInNanoseconds()
{
    struct timespec time;
    clock_gettime(CLOCK_MONOTONIC, &time);

    return static_cast<uint64_t>(time.tv_sec) * 1000000000ULL + static_cast<uint64_t>(time.tv_nsec);
}

void SleepMilliseconds(int milliseconds)
{
    struct timespec time = { 0, milliseconds * 1000000L };
    nanosleep(&time, nullptr);
}

void WakeUp(int descriptor)
{
    uint64_t value = 1;
    ssize_t bytesWritten = write(descriptor, &value, sizeof(value));
    (void)bytesWritten;
}

void ResetWakeUp(int descriptor)
{
    uint64_t value;
    ssize_t bytesRead = read(descriptor, &value, sizeof(value));
    (void)bytesRead;
}

void TrySetRealtimePriority()
{
    // Realtime scheduling usually requires privileges (CAP_SYS_NICE or RLIMIT_RTPRIO),
    // so a failure is ignored and the thread keeps the default priority
    struct sched_param schedulingParameters {};
    schedulingParameters.sched_priority = sched_get_priority_max(SCHED_FIFO);
    pthread_setschedparam(pthread_self(), SCHED_FIFO, &schedulingParameters);
}

/* ================================
   Configuration
================================ */

typedef void (*NativeApiActivityCallback)(const char* record);

struct Configuration
{
    NativeApiActivityCallback activityCallback;
};

API_EXPORT CONFIGURATION_GETRESULT GetConfiguration_Lin(
    NativeApiActivityCallback activityCallback,
    Configuration** configuration,
    int* errorCode)
{
    *errorCode = 0;

    Configuration* config = new Configuration();

    config->activityCallback = activityCallback;

    *configuration = config;
    config->activityCallback("Configuration initialized for Linux");

    return CONFIGURATION_GETRESULT_OK;
}

API_EXPORT CONFIGURATION_CLEANUPRESULT CleanupConfiguration(Configuration* configuration)
{
    delete configuration;

    return CONFIGURATION_CLEANUPRESULT_OK;
}

API_EXPORT CONFIGURATION_API_TYPE GetApiType(Configuration* configuration)
{
    return CONFIGURATION_API_TYPE_ALSA;
}

API_EXPORT bool IsVirtualDeviceApiAvailable(Configuration* configuration)
{
    return true;
}

API_EXPORT bool IsDevicesCachingRequired(Configuration* configuration)
{
    return false;
}

API_EXPORT bool IsDevicesWatcherApiAvailable(Configuration* configuration)
{
    return true;
}

API_EXPORT void CheckNativeApiActivityCallback(Configuration* configuration)
{
    configuration->activityCallback("Native API activity callback works!");
}

/* ================================
   High-precision tick generator
================================ */

struct TickGeneratorInfo;

struct TickGeneratorSessionHandle
{
    pthread_t thread;
    // The opener and the worker each own one reference; every started tick generator owns one more.
    std::atomic<int> references{2};
    std::atomic<bool> sessionClosed{false};
    std::atomic<bool> threadExited{false};
    int epollDescriptor = -1;
    int wakeupDescriptor = -1;

    std::mutex lock;
    bool threadLoopExited = false;
    std::vector<TickGeneratorInfo*> registeredInfos;
    std::vector<TickGeneratorInfo*> pendingRemovals;
};

struct TickGeneratorInfo
{
    // The owner (managed side) and the session registration each own one reference.
    std::atomic<int> references{2};
    std::atomic<bool> stopped{false};
    void (*callback)(void*);
    void (*releaseCallback)(void*) = nullptr;
    void* callbackContext;
    int timerDescriptor = -1;
    TickGeneratorSessionHandle* sessionHandle = nullptr;
};

void ReleaseTickGeneratorSession(TickGeneratorSessionHandle* sessionHandle)
{
    if (sessionHandle->references.fetch_sub(1) != 1)
        return;

    if (sessionHandle->wakeupDescriptor >= 0)
        close(sessionHandle->wakeupDescriptor);

    if (sessionHandle->epollDescriptor >= 0)
        close(sessionHandle->epollDescriptor);

    delete sessionHandle;
}

void ReleaseTickGeneratorInfo(TickGeneratorInfo* tickGeneratorInfo)
{
    if (tickGeneratorInfo->references.fetch_sub(1) != 1)
        return;

    if (tickGeneratorInfo->timerDescriptor >= 0)
        close(tickGeneratorInfo->timerDescriptor);

    if (tickGeneratorInfo->releaseCallback != nullptr)
        tickGeneratorInfo->releaseCallback(tickGeneratorInfo->callbackContext);

    TickGeneratorSessionHandle* sessionHandle = tickGeneratorInfo->sessionHandle;
    delete tickGeneratorInfo;

    if (sessionHandle != nullptr)
        ReleaseTickGeneratorSession(sessionHandle);
}

void UnregisterTickGeneratorInfos(TickGeneratorSessionHandle* sessionHandle, const std::vector<TickGeneratorInfo*>& infos)
{
    for (TickGeneratorInfo* tickGeneratorInfo : infos)
    {
        epoll_ctl(sessionHandle->epollDescriptor, EPOLL_CTL_DEL, tickGeneratorInfo->timerDescriptor, nullptr);
        ReleaseTickGeneratorInfo(tickGeneratorInfo);
    }
}

void ProcessPendingTickGeneratorRemovals(TickGeneratorSessionHandle* sessionHandle)
{
    std::vector<TickGeneratorInfo*> pendingRemovals;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->lock);

        if (sessionHandle->pendingRemovals.empty())
            return;

        pendingRemovals.swap(sessionHandle->pendingRemovals);

        auto& registeredInfos = sessionHandle->registeredInfos;

        for (TickGeneratorInfo* tickGeneratorInfo : pendingRemovals)
        {
            registeredInfos.erase(std::remove(registeredInfos.begin(), registeredInfos.end(), tickGeneratorInfo), registeredInfos.end());
        }
    }

    // Release callbacks call managed code, so they are invoked outside of the lock
    UnregisterTickGeneratorInfos(sessionHandle, pendingRemovals);
}

void* TickGeneratorSessionThreadRoutine(void* data)
{
    TickGeneratorSessionHandle* sessionHandle = static_cast<TickGeneratorSessionHandle*>(data);

    TrySetRealtimePriority();

    const int maxEventsCount = 16;
    struct epoll_event events[maxEventsCount];

    bool running = true;

    while (running)
    {
        int eventsCount = epoll_wait(sessionHandle->epollDescriptor, events, maxEventsCount, -1);
        if (eventsCount < 0)
        {
            if (errno != EINTR)
                SleepMilliseconds(1);

            continue;
        }

        for (int i = 0; i < eventsCount; i++)
        {
            if (events[i].data.ptr == nullptr)
            {
                ResetWakeUp(sessionHandle->wakeupDescriptor);

                if (sessionHandle->sessionClosed.load())
                    running = false;

                continue;
            }

            TickGeneratorInfo* tickGeneratorInfo = static_cast<TickGeneratorInfo*>(events[i].data.ptr);

            uint64_t expirationsCount;
            ssize_t bytesRead = read(tickGeneratorInfo->timerDescriptor, &expirationsCount, sizeof(expirationsCount));
            if (bytesRead != sizeof(expirationsCount))
                continue;

            if (!tickGeneratorInfo->stopped.load())
                tickGeneratorInfo->callback(tickGeneratorInfo->callbackContext);
        }

        // Tick generators are unregistered only here, so infos referenced by
        // the events batch above stay valid while the batch is processed
        ProcessPendingTickGeneratorRemovals(sessionHandle);
    }

    std::vector<TickGeneratorInfo*> registeredInfos;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->lock);

        sessionHandle->threadLoopExited = true;
        registeredInfos.swap(sessionHandle->registeredInfos);
        sessionHandle->pendingRemovals.clear();
    }

    UnregisterTickGeneratorInfos(sessionHandle, registeredInfos);

    sessionHandle->threadExited.store(true);
    ReleaseTickGeneratorSession(sessionHandle);

    return nullptr;
}

API_EXPORT TGSESSION_OPENRESULT OpenTickGeneratorSession(void** handle, int* errorCode)
{
    *errorCode = 0;

    TickGeneratorSessionHandle* sessionHandle = new TickGeneratorSessionHandle();

    sessionHandle->epollDescriptor = epoll_create1(EPOLL_CLOEXEC);
    if (sessionHandle->epollDescriptor < 0)
    {
        *errorCode = errno;
        delete sessionHandle;
        return TGSESSION_OPENRESULT_FAILEDCREATEEPOLL;
    }

    sessionHandle->wakeupDescriptor = eventfd(0, EFD_NONBLOCK | EFD_CLOEXEC);
    if (sessionHandle->wakeupDescriptor < 0)
    {
        *errorCode = errno;
        close(sessionHandle->epollDescriptor);
        delete sessionHandle;
        return TGSESSION_OPENRESULT_FAILEDCREATEWAKEUPEVENT;
    }

    struct epoll_event wakeupEvent {};
    wakeupEvent.events = EPOLLIN;
    wakeupEvent.data.ptr = nullptr;

    if (epoll_ctl(sessionHandle->epollDescriptor, EPOLL_CTL_ADD, sessionHandle->wakeupDescriptor, &wakeupEvent) != 0)
    {
        *errorCode = errno;
        close(sessionHandle->wakeupDescriptor);
        close(sessionHandle->epollDescriptor);
        delete sessionHandle;
        return TGSESSION_OPENRESULT_FAILEDREGISTERWAKEUPEVENT;
    }

    int pthreadCreateResult = pthread_create(&sessionHandle->thread, nullptr, TickGeneratorSessionThreadRoutine, sessionHandle);
    if (pthreadCreateResult != 0)
    {
        *errorCode = pthreadCreateResult;
        close(sessionHandle->wakeupDescriptor);
        close(sessionHandle->epollDescriptor);
        delete sessionHandle;
        return TGSESSION_OPENRESULT_FAILEDSTARTTHREAD;
    }

    *handle = sessionHandle;

    return TGSESSION_OPENRESULT_OK;
}

API_EXPORT TGSESSION_CLOSERESULT CloseTickGeneratorSession(void* handle, int* errorCode)
{
    *errorCode = 0;

    TickGeneratorSessionHandle* sessionHandle = static_cast<TickGeneratorSessionHandle*>(handle);

    if (sessionHandle->sessionClosed.exchange(true) == true)
        return TGSESSION_CLOSERESULT_OK;

    WakeUp(sessionHandle->wakeupDescriptor);

    if (pthread_equal(pthread_self(), sessionHandle->thread) != 0)
    {
        pthread_detach(sessionHandle->thread);
        ReleaseTickGeneratorSession(sessionHandle);
        return TGSESSION_CLOSERESULT_THREADEXITTIMEOUT;
    }

    const int maxWaitMs = 500;
    const int pollIntervalMs = 10;
    int waitedMs = 0;

    while (sessionHandle->threadExited.load() == false && waitedMs < maxWaitMs)
    {
        SleepMilliseconds(pollIntervalMs);
        waitedMs += pollIntervalMs;
    }

    TGSESSION_CLOSERESULT result;

    if (sessionHandle->threadExited.load())
    {
        int joinResult = pthread_join(sessionHandle->thread, nullptr);
        if (joinResult == 0)
            result = TGSESSION_CLOSERESULT_OK;
        else
        {
            *errorCode = joinResult;
            pthread_detach(sessionHandle->thread);
            result = TGSESSION_CLOSERESULT_THREADEXITTIMEOUT;
        }
    }
    else
    {
        pthread_detach(sessionHandle->thread);
        result = TGSESSION_CLOSERESULT_THREADEXITTIMEOUT;
    }

    ReleaseTickGeneratorSession(sessionHandle);

    return result;
}

API_EXPORT TG_STARTRESULT StartHighPrecisionTickGenerator_Lin(
    int interval,
    void* sessionHandle,
    void (*callback)(void*),
    void (*releaseCallback)(void*),
    void* callbackContext,
    TickGeneratorInfo** info,
    int* errorCode)
{
    *errorCode = 0;

    TickGeneratorSessionHandle* pSessionHandle = static_cast<TickGeneratorSessionHandle*>(sessionHandle);

    int timerDescriptor = timerfd_create(CLOCK_MONOTONIC, TFD_NONBLOCK | TFD_CLOEXEC);
    if (timerDescriptor < 0)
    {
        *errorCode = errno;
        return TG_STARTRESULT_FAILEDCREATETIMER;
    }

    struct itimerspec timerSpecification {};
    timerSpecification.it_interval.tv_sec = interval / 1000;
    timerSpecification.it_interval.tv_nsec = static_cast<long>(interval % 1000) * 1000000L;
    timerSpecification.it_value = timerSpecification.it_interval;

    TickGeneratorInfo* tickGeneratorInfo = new TickGeneratorInfo();
    tickGeneratorInfo->callback = callback;
    tickGeneratorInfo->callbackContext = callbackContext;
    tickGeneratorInfo->timerDescriptor = timerDescriptor;

    struct epoll_event timerEvent {};
    timerEvent.events = EPOLLIN;
    timerEvent.data.ptr = tickGeneratorInfo;

    {
        std::lock_guard<std::mutex> lock(pSessionHandle->lock);

        if (pSessionHandle->sessionClosed.load() || pSessionHandle->threadLoopExited)
        {
            close(timerDescriptor);
            delete tickGeneratorInfo;
            return TG_STARTRESULT_SESSIONCLOSED;
        }

        if (timerfd_settime(timerDescriptor, 0, &timerSpecification, nullptr) != 0)
        {
            *errorCode = errno;
            close(timerDescriptor);
            delete tickGeneratorInfo;
            return TG_STARTRESULT_FAILEDSETTIMER;
        }

        if (epoll_ctl(pSessionHandle->epollDescriptor, EPOLL_CTL_ADD, timerDescriptor, &timerEvent) != 0)
        {
            *errorCode = errno;
            close(timerDescriptor);
            delete tickGeneratorInfo;
            return TG_STARTRESULT_FAILEDREGISTERTIMER;
        }

        pSessionHandle->references.fetch_add(1);
        tickGeneratorInfo->sessionHandle = pSessionHandle;
        tickGeneratorInfo->releaseCallback = releaseCallback;
        pSessionHandle->registeredInfos.push_back(tickGeneratorInfo);
    }

    *info = tickGeneratorInfo;

    return TG_STARTRESULT_OK;
}

API_EXPORT TG_STOPRESULT StopHighPrecisionTickGenerator(void* sessionHandle, TickGeneratorInfo* tickGeneratorInfo, int* errorCode)
{
    *errorCode = 0;

    tickGeneratorInfo->stopped.store(true);

    TickGeneratorSessionHandle* pSessionHandle = tickGeneratorInfo->sessionHandle;
    bool removalQueued = false;

    {
        std::lock_guard<std::mutex> lock(pSessionHandle->lock);

        // After the session thread has exited, the registration reference is already released
        if (!pSessionHandle->threadLoopExited)
        {
            pSessionHandle->pendingRemovals.push_back(tickGeneratorInfo);
            removalQueued = true;
        }
    }

    if (removalQueued)
        WakeUp(pSessionHandle->wakeupDescriptor);

    ReleaseTickGeneratorInfo(tickGeneratorInfo);

    return TG_STOPRESULT_OK;
}

/* ================================
   Devices common
================================ */

struct EndpointInfoBase
{
    int client = 0;
    int port = 0;

    const char* name = nullptr;
    const char* id = nullptr;

    const char* deviceId = nullptr;
    const char* deviceName = nullptr;
};

void InitializeEndpointInfo(EndpointInfoBase* info, int client, int port, const char* name, const char* clientName)
{
    info->client = client;
    info->port = port;
    info->name = CloneCString(name != nullptr ? name : "");

    char idBuffer[32];
    snprintf(idBuffer, sizeof(idBuffer), "%d:%d", client, port);
    info->id = CloneCString(idBuffer);

    char deviceIdBuffer[16];
    snprintf(deviceIdBuffer, sizeof(deviceIdBuffer), "%d", client);
    info->deviceId = CloneCString(deviceIdBuffer);
    info->deviceName = CloneCString(clientName != nullptr ? clientName : "");
}

void CopyEndpointInfo(const EndpointInfoBase* source, EndpointInfoBase* destination)
{
    destination->client = source->client;
    destination->port = source->port;
    destination->name = CloneCString(source->name);
    destination->id = CloneCString(source->id);
    destination->deviceId = CloneCString(source->deviceId);
    destination->deviceName = CloneCString(source->deviceName);
}

void FreeEndpointInfoStrings(EndpointInfoBase* info)
{
    delete[] info->name;
    delete[] info->id;
    delete[] info->deviceId;
    delete[] info->deviceName;

    info->name = nullptr;
    info->id = nullptr;
    info->deviceId = nullptr;
    info->deviceName = nullptr;
}

struct InputEndpointInfo : EndpointInfoBase
{};

API_EXPORT void CloneInputEndpointInfo(InputEndpointInfo* source, InputEndpointInfo** info)
{
    InputEndpointInfo* result = new InputEndpointInfo();
    CopyEndpointInfo(source, result);

    *info = result;
}

API_EXPORT void DeleteInputEndpointInfo(InputEndpointInfo* info)
{
    if (info == nullptr)
        return;

    FreeEndpointInfoStrings(info);
    delete info;
}

struct OutputEndpointInfo : EndpointInfoBase
{};

API_EXPORT void CloneOutputEndpointInfo(OutputEndpointInfo* source, OutputEndpointInfo** info)
{
    OutputEndpointInfo* result = new OutputEndpointInfo();
    CopyEndpointInfo(source, result);

    *info = result;
}

API_EXPORT void DeleteOutputEndpointInfo(OutputEndpointInfo* info)
{
    if (info == nullptr)
        return;

    FreeEndpointInfoStrings(info);
    delete info;
}

API_EXPORT DEVICE_GETDEVICEINFORESULT GetDeviceInformation(
    EndpointInfoBase* deviceInfo,
    Configuration* configuration,
    const char** id,
    const char** name,
    const char** manufacturer,
    const char** model,
    const char** driverVersion,
    int* errorCode)
{
    *errorCode = 0;

    // A sequencer client represents the device; manufacturer, model and
    // driver version are not provided by the ALSA sequencer API
    *id = deviceInfo->deviceId;
    *name = deviceInfo->deviceName;
    *manufacturer = nullptr;
    *model = nullptr;
    *driverVersion = nullptr;

    return DEVICE_GETDEVICEINFORESULT_OK;
}

/* ================================
   Session
================================ */

typedef void (*InputEndpointCallback)(void* info, SESSION_CALLBACKOPERATION operation);
typedef void (*OutputEndpointCallback)(void* info, SESSION_CALLBACKOPERATION operation);
typedef void (*BytesReceivedCallback)(void* context, const unsigned char* bytes, int size, int64_t timestamp);
typedef void (*ReleaseBytesReceivedCallbackContext)(void* context);

typedef std::pair<int, int> EndpointAddress;

struct EndpointSnapshot
{
    std::string name;
    std::string clientName;
};

typedef std::map<EndpointAddress, EndpointSnapshot> EndpointsSnapshots;

struct InputEndpointHandle;
struct OutputEndpointHandle;
struct VirtualDeviceInfo;

// Either an echo of a virtual device or an event sent by an output endpoint on the worker thread
struct PendingEvent
{
    VirtualDeviceInfo* virtualDeviceInfo = nullptr;
    OutputEndpointHandle* outputEndpointHandle = nullptr;
    snd_seq_event_t event;
    // Variable-length data of the event is owned here, since the sequencer
    // input buffer is reused by subsequent reads
    std::vector<unsigned char> data;
    uint64_t queuedTimestamp;
};

struct SessionHandle
{
    // The configuration can be cleaned up before the session, so the callback is stored directly
    NativeApiActivityCallback activityCallback = nullptr;
    snd_seq_t* sequencer = nullptr;
    int clientId = -1;
    int announcePort = -1;
    int wakeupDescriptor = -1;
    snd_midi_event_t* decoder = nullptr;
    pthread_t thread;
    std::atomic<bool> sessionClosed{false};

    InputEndpointCallback inputEndpointCallback = nullptr;
    OutputEndpointCallback outputEndpointCallback = nullptr;

    // Guards all sequencer calls except reading of incoming events (done by the worker only);
    // must never be held while acquiring dispatchLock
    std::mutex sequencerLock;
    bool sequencerClosed = false;

    // Guards the handles maps and pending events; must never be held while
    // managed callbacks are invoked
    std::mutex dispatchLock;
    std::unordered_map<int, InputEndpointHandle*> inputEndpointsHandles;
    std::unordered_map<int, VirtualDeviceInfo*> virtualDevices;
    std::deque<PendingEvent> pendingEvents;

    // Used by the worker only once the session is opened
    EndpointsSnapshots inputEndpoints;
    EndpointsSnapshots outputEndpoints;

    SessionHandle* nextRetainedSession = nullptr;
};

struct InputEndpointHandle
{
    // The owner and every in-flight dispatch of incoming data own one reference each
    std::atomic<int> references{1};
    SessionHandle* sessionHandle;
    int sourceClient;
    int sourcePort;
    int port;
    // Set under sequencerLock and read by the worker to estimate how many cells an echo takes
    std::atomic<bool> connected{false};
    BytesReceivedCallback callback;
    // Called once the last reference is released, so the context stays valid for in-flight dispatches
    ReleaseBytesReceivedCallbackContext releaseCallback;
    void* callbackContext;
};

struct OutputEndpointHandle
{
    SessionHandle* sessionHandle;
    int port;
    snd_midi_event_t* encoder;
    // Events sent to a virtual device of the same session take cells of the session's input pool
    bool isSessionDestination = false;
};

struct VirtualDeviceInfo
{
    SessionHandle* sessionHandle;
    int port;
    InputEndpointInfo* inputEndpointInfo = nullptr;
    OutputEndpointInfo* outputEndpointInfo = nullptr;
    std::atomic<bool> isMuted{false};
};

static SessionHandle* retainedSessionHandles = nullptr;
static std::mutex retainedSessionHandlesLock;

void RetainSessionHandle(SessionHandle* sessionHandle)
{
    // Endpoints handles refer to the session, so it's kept alive until process termination
    std::lock_guard<std::mutex> lock(retainedSessionHandlesLock);
    sessionHandle->nextRetainedSession = retainedSessionHandles;
    retainedSessionHandles = sessionHandle;
}

const unsigned int InputEndpointCapabilities = SND_SEQ_PORT_CAP_READ | SND_SEQ_PORT_CAP_SUBS_READ;
const unsigned int OutputEndpointCapabilities = SND_SEQ_PORT_CAP_WRITE | SND_SEQ_PORT_CAP_SUBS_WRITE;

const int MaxSendAttemptsCount = 2000;
const int MaxPendingEventsCount = 10000;
const uint64_t MaxPendingEventAgeInNanoseconds = 1000000000ULL;
const int PendingEventsRetryIntervalMs = 1;
const int SysExChunkSize = 256;
const int DecoderBufferSize = 256;
const int ShortEventEncoderBufferSize = 16;
const int InputBufferSize = 64 * 1024;
const int InputPoolSize = 1000;
// Part of the input pool kept free for events of other clients while the session sends to itself
const int InputPoolReservedCellsDivisor = 10;

// Port is AnyPort to address all ports of the client
struct EndpointsScope
{
    int client;
    int port;
};

const int AnyPort = -1;

bool IsInScope(const EndpointAddress& address, const EndpointsScope& scope)
{
    return address.first == scope.client && (scope.port == AnyPort || address.second == scope.port);
}

void AddEndpointSnapshot(snd_seq_port_info_t* portInfo, const char* clientName, unsigned int requiredCapabilities, EndpointsSnapshots& endpoints)
{
    unsigned int capabilities = snd_seq_port_info_get_capability(portInfo);
    if ((capabilities & SND_SEQ_PORT_CAP_NO_EXPORT) != 0)
        return;

    if ((capabilities & requiredCapabilities) != requiredCapabilities)
        return;

    EndpointSnapshot snapshot;
    snapshot.name = snd_seq_port_info_get_name(portInfo);
    snapshot.clientName = clientName != nullptr ? clientName : "";

    EndpointAddress address(snd_seq_port_info_get_client(portInfo), snd_seq_port_info_get_port(portInfo));
    endpoints[address] = snapshot;
}

void QueryClientEndpoints(snd_seq_t* sequencer, snd_seq_client_info_t* clientInfo, int port, unsigned int requiredCapabilities, EndpointsSnapshots& endpoints)
{
    int client = snd_seq_client_info_get_client(clientInfo);
    const char* clientName = snd_seq_client_info_get_name(clientInfo);

    snd_seq_port_info_t* portInfo;
    snd_seq_port_info_alloca(&portInfo);

    if (port != AnyPort)
    {
        if (snd_seq_get_any_port_info(sequencer, client, port, portInfo) >= 0)
            AddEndpointSnapshot(portInfo, clientName, requiredCapabilities, endpoints);

        return;
    }

    snd_seq_port_info_set_client(portInfo, client);
    snd_seq_port_info_set_port(portInfo, -1);

    while (snd_seq_query_next_port(sequencer, portInfo) >= 0)
    {
        AddEndpointSnapshot(portInfo, clientName, requiredCapabilities, endpoints);
    }
}

void QueryEndpoints(snd_seq_t* sequencer, unsigned int requiredCapabilities, EndpointsSnapshots& endpoints)
{
    snd_seq_client_info_t* clientInfo;
    snd_seq_client_info_alloca(&clientInfo);

    snd_seq_client_info_set_client(clientInfo, -1);

    while (snd_seq_query_next_client(sequencer, clientInfo) >= 0)
    {
        if (snd_seq_client_info_get_client(clientInfo) == SND_SEQ_CLIENT_SYSTEM)
            continue;

        QueryClientEndpoints(sequencer, clientInfo, AnyPort, requiredCapabilities, endpoints);
    }
}

void QueryEndpoints(snd_seq_t* sequencer, unsigned int requiredCapabilities, const EndpointsScope& scope, EndpointsSnapshots& endpoints)
{
    if (scope.client == SND_SEQ_CLIENT_SYSTEM)
        return;

    snd_seq_client_info_t* clientInfo;
    snd_seq_client_info_alloca(&clientInfo);

    if (snd_seq_get_any_client_info(sequencer, scope.client, clientInfo) < 0)
        return;

    QueryClientEndpoints(sequencer, clientInfo, scope.port, requiredCapabilities, endpoints);
}

bool IsSendRetryable(int result)
{
    return result == -EAGAIN || result == -ENOMEM;
}

void ReleaseInputEndpointHandle(InputEndpointHandle* inputEndpointHandle)
{
    if (inputEndpointHandle->references.fetch_sub(1) != 1)
        return;

    if (inputEndpointHandle->releaseCallback != nullptr)
        inputEndpointHandle->releaseCallback(inputEndpointHandle->callbackContext);

    delete inputEndpointHandle;
}

// Returns the number of cells the event takes in a memory pool of a receiver
int GetEventCellsCount(const snd_seq_event_t* event)
{
    int cellsCount = 1;

    if ((event->flags & SND_SEQ_EVENT_LENGTH_MASK) == SND_SEQ_EVENT_LENGTH_VARIABLE)
        cellsCount += static_cast<int>((event->data.ext.len + sizeof(snd_seq_event_t) - 1) / sizeof(snd_seq_event_t));

    return cellsCount;
}

// Must be called with sequencerLock held. If an event can't be put into the input pool of a client,
// the kernel marks its input FIFO as overflowed and drops all the events in the FIFO on the next read.
// So events to the session itself are sent only if there is enough room, leaving the reserve for
// events of other clients. Returns 0 if the event can be sent, -EAGAIN if there is no room now
// and -ENOSPC if the event needs more cells than the entire pool holds, so it can never be delivered
// without overflow
int CheckInputPoolRoom(SessionHandle* sessionHandle, int requiredCellsCount)
{
    if (requiredCellsCount <= 0)
        return 0;

    snd_seq_client_pool_t* pool;
    snd_seq_client_pool_alloca(&pool);

    // The room can't be checked then, so the event is sent as is
    if (snd_seq_get_client_pool(sessionHandle->sequencer, pool) < 0)
        return 0;

    int poolSize = static_cast<int>(snd_seq_client_pool_get_input_pool(pool));
    if (requiredCellsCount > poolSize)
        return -ENOSPC;

    int freeCellsCount = static_cast<int>(snd_seq_client_pool_get_input_free(pool));
    int reservedCellsCount = poolSize / InputPoolReservedCellsDivisor;

    return freeCellsCount >= std::min(requiredCellsCount + reservedCellsCount, poolSize)
        ? 0
        : -EAGAIN;
}

// The sequencer lock is acquired per attempt only, so the session worker can
// proceed (and free the memory pool of a receiver) between attempts; requiredInputCellsCount
// is the number of cells the event takes in the session's own input pool
int SendEvent(SessionHandle* sessionHandle, snd_seq_event_t* event, int maxAttemptsCount, int requiredInputCellsCount)
{
    int result = 0;

    for (int i = 0; i < maxAttemptsCount; i++)
    {
        {
            std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

            if (sessionHandle->sequencerClosed)
                return -ENODEV;

            result = CheckInputPoolRoom(sessionHandle, requiredInputCellsCount);
            if (result == 0)
                result = snd_seq_event_output_direct(sessionHandle->sequencer, event);
        }

        if (result >= 0)
            return 0;

        if (!IsSendRetryable(result))
            return result;

        if (i + 1 < maxAttemptsCount)
            SleepMilliseconds(1);
    }

    return result;
}

template<typename TInfo>
TInfo* CreateEndpointInfo(const EndpointAddress& address, const EndpointSnapshot& snapshot)
{
    TInfo* info = new TInfo();
    InitializeEndpointInfo(info, address.first, address.second, snapshot.name.c_str(), snapshot.clientName.c_str());
    return info;
}

bool AreSnapshotsEqual(const EndpointSnapshot& snapshot1, const EndpointSnapshot& snapshot2)
{
    return snapshot1.name == snapshot2.name && snapshot1.clientName == snapshot2.clientName;
}

typedef std::vector<std::pair<EndpointAddress, EndpointSnapshot>> EndpointsChanges;

void RemoveCachedEndpoints(EndpointsSnapshots& cachedEndpoints, const EndpointsScope& scope, EndpointsChanges& removedEndpoints)
{
    for (auto cachedEndpoint = cachedEndpoints.begin(); cachedEndpoint != cachedEndpoints.end();)
    {
        if (IsInScope(cachedEndpoint->first, scope))
        {
            removedEndpoints.push_back(*cachedEndpoint);
            cachedEndpoint = cachedEndpoints.erase(cachedEndpoint);
        }
        else
        {
            ++cachedEndpoint;
        }
    }
}

// Only endpoints within the scope are compared, so endpoints of other clients or
// ports are not affected by changes which haven't been announced yet
void UpdateCachedEndpoints(
    EndpointsSnapshots& cachedEndpoints,
    const EndpointsSnapshots& currentEndpoints,
    const EndpointsScope& scope,
    EndpointsChanges& removedEndpoints,
    EndpointsChanges& addedEndpoints)
{
    for (auto cachedEndpoint = cachedEndpoints.begin(); cachedEndpoint != cachedEndpoints.end();)
    {
        if (!IsInScope(cachedEndpoint->first, scope))
        {
            ++cachedEndpoint;
            continue;
        }

        auto currentEndpoint = currentEndpoints.find(cachedEndpoint->first);
        if (currentEndpoint == currentEndpoints.end() || !AreSnapshotsEqual(currentEndpoint->second, cachedEndpoint->second))
        {
            removedEndpoints.push_back(*cachedEndpoint);
            cachedEndpoint = cachedEndpoints.erase(cachedEndpoint);
        }
        else
        {
            ++cachedEndpoint;
        }
    }

    for (const auto& currentEndpoint : currentEndpoints)
    {
        if (cachedEndpoints.find(currentEndpoint.first) != cachedEndpoints.end())
            continue;

        addedEndpoints.push_back(currentEndpoint);
        cachedEndpoints.insert(currentEndpoint);
    }
}

template<typename TInfo>
void ReportEndpointsChanges(
    SessionHandle* sessionHandle,
    const EndpointsChanges& removedEndpoints,
    const EndpointsChanges& addedEndpoints,
    void (*callback)(void*, SESSION_CALLBACKOPERATION))
{
    if (callback == nullptr)
        return;

    for (const auto& removedEndpoint : removedEndpoints)
    {
        if (sessionHandle->sessionClosed.load())
            return;

        callback(CreateEndpointInfo<TInfo>(removedEndpoint.first, removedEndpoint.second), SESSION_CALLBACKOPERATION_ENDPOINTREMOVED);
    }

    for (const auto& addedEndpoint : addedEndpoints)
    {
        if (sessionHandle->sessionClosed.load())
            return;

        callback(CreateEndpointInfo<TInfo>(addedEndpoint.first, addedEndpoint.second), SESSION_CALLBACKOPERATION_ENDPOINTADDED);
    }
}

// Announcements are processed by the address they refer to, so the cached endpoints follow
// the lifetime of every port even if its address and name are reused by a new port before
// the announcements are handled
void HandleAnnounceEvent(SessionHandle* sessionHandle, snd_seq_event_t* event)
{
    EndpointsScope scope;
    scope.client = event->data.addr.client;
    scope.port = AnyPort;

    bool isExitAnnouncement = false;

    switch (event->type)
    {
    case SND_SEQ_EVENT_CLIENT_START:
    case SND_SEQ_EVENT_CLIENT_CHANGE:
        break;
    case SND_SEQ_EVENT_CLIENT_EXIT:
        isExitAnnouncement = true;
        break;
    case SND_SEQ_EVENT_PORT_START:
    case SND_SEQ_EVENT_PORT_CHANGE:
        scope.port = event->data.addr.port;
        break;
    case SND_SEQ_EVENT_PORT_EXIT:
        scope.port = event->data.addr.port;
        isExitAnnouncement = true;
        break;
    default:
        return;
    }

    EndpointsChanges removedInputEndpoints;
    EndpointsChanges addedInputEndpoints;
    EndpointsChanges removedOutputEndpoints;
    EndpointsChanges addedOutputEndpoints;

    if (isExitAnnouncement)
    {
        // A port at the address now (if any) is a new one which is announced separately
        RemoveCachedEndpoints(sessionHandle->inputEndpoints, scope, removedInputEndpoints);
        RemoveCachedEndpoints(sessionHandle->outputEndpoints, scope, removedOutputEndpoints);
    }
    else
    {
        EndpointsSnapshots currentInputEndpoints;
        EndpointsSnapshots currentOutputEndpoints;

        {
            std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

            if (sessionHandle->sequencerClosed)
                return;

            QueryEndpoints(sessionHandle->sequencer, InputEndpointCapabilities, scope, currentInputEndpoints);
            QueryEndpoints(sessionHandle->sequencer, OutputEndpointCapabilities, scope, currentOutputEndpoints);
        }

        UpdateCachedEndpoints(sessionHandle->inputEndpoints, currentInputEndpoints, scope, removedInputEndpoints, addedInputEndpoints);
        UpdateCachedEndpoints(sessionHandle->outputEndpoints, currentOutputEndpoints, scope, removedOutputEndpoints, addedOutputEndpoints);
    }

    ReportEndpointsChanges<InputEndpointInfo>(sessionHandle, removedInputEndpoints, addedInputEndpoints, sessionHandle->inputEndpointCallback);
    ReportEndpointsChanges<OutputEndpointInfo>(sessionHandle, removedOutputEndpoints, addedOutputEndpoints, sessionHandle->outputEndpointCallback);
}

bool IsVirtualDeviceActive(SessionHandle* sessionHandle, int port, VirtualDeviceInfo* virtualDeviceInfo)
{
    auto virtualDevice = sessionHandle->virtualDevices.find(port);
    return virtualDevice != sessionHandle->virtualDevices.end() &&
        virtualDevice->second == virtualDeviceInfo &&
        !virtualDeviceInfo->isMuted.load();
}

// Must be called with dispatchLock held; returns the number of the session's input endpoints
// an echo of the virtual device is delivered to
int GetSessionSubscribersCount(SessionHandle* sessionHandle, int virtualDevicePort)
{
    int subscribersCount = 0;

    for (const auto& inputEndpoint : sessionHandle->inputEndpointsHandles)
    {
        InputEndpointHandle* inputEndpointHandle = inputEndpoint.second;
        if (inputEndpointHandle->connected.load() &&
            inputEndpointHandle->sourceClient == sessionHandle->clientId &&
            inputEndpointHandle->sourcePort == virtualDevicePort)
        {
            subscribersCount++;
        }
    }

    return subscribersCount;
}

// Must be called by the worker with dispatchLock held; a single attempt is made only,
// since the worker must keep draining its own input to free memory pools
int SendPendingEvent(SessionHandle* sessionHandle, PendingEvent& pendingEvent)
{
    if ((pendingEvent.event.flags & SND_SEQ_EVENT_LENGTH_MASK) == SND_SEQ_EVENT_LENGTH_VARIABLE)
    {
        pendingEvent.event.data.ext.ptr = pendingEvent.data.data();
        pendingEvent.event.data.ext.len = static_cast<unsigned int>(pendingEvent.data.size());
    }

    int requiredInputCellsCount = 0;

    if (pendingEvent.virtualDeviceInfo != nullptr)
        requiredInputCellsCount = GetEventCellsCount(&pendingEvent.event) * GetSessionSubscribersCount(sessionHandle, pendingEvent.virtualDeviceInfo->port);
    else if (pendingEvent.outputEndpointHandle->isSessionDestination)
        requiredInputCellsCount = GetEventCellsCount(&pendingEvent.event);

    return SendEvent(sessionHandle, &pendingEvent.event, 1, requiredInputCellsCount);
}

bool IsPendingEventSourceActive(SessionHandle* sessionHandle, const PendingEvent& pendingEvent)
{
    // Events of an output endpoint are removed from the queue when the endpoint is closed
    if (pendingEvent.virtualDeviceInfo == nullptr)
        return true;

    return IsVirtualDeviceActive(sessionHandle, pendingEvent.event.source.port, pendingEvent.virtualDeviceInfo);
}

// Must be called by the worker with dispatchLock held
int FlushPendingEvents(SessionHandle* sessionHandle, int& droppedEventsCount)
{
    auto& pendingEvents = sessionHandle->pendingEvents;
    uint64_t currentTimestamp = GetCurrentTimestampInNanoseconds();
    int lastError = 0;

    while (!pendingEvents.empty())
    {
        PendingEvent& pendingEvent = pendingEvents.front();

        if (IsPendingEventSourceActive(sessionHandle, pendingEvent))
        {
            int result = SendPendingEvent(sessionHandle, pendingEvent);
            if (IsSendRetryable(result) && currentTimestamp - pendingEvent.queuedTimestamp < MaxPendingEventAgeInNanoseconds)
                break;

            if (result < 0 && result != -ENODEV)
            {
                droppedEventsCount++;
                lastError = result;
            }
        }

        pendingEvents.pop_front();
    }

    return lastError;
}

// Must be called with dispatchLock held; the event is queued as is
int QueuePendingEvent(
    SessionHandle* sessionHandle,
    VirtualDeviceInfo* virtualDeviceInfo,
    OutputEndpointHandle* outputEndpointHandle,
    const snd_seq_event_t* event)
{
    auto& pendingEvents = sessionHandle->pendingEvents;

    if (pendingEvents.size() >= static_cast<size_t>(MaxPendingEventsCount))
        return -ENOSPC;

    pendingEvents.emplace_back();

    PendingEvent& pendingEvent = pendingEvents.back();
    pendingEvent.virtualDeviceInfo = virtualDeviceInfo;
    pendingEvent.outputEndpointHandle = outputEndpointHandle;
    pendingEvent.event = *event;
    pendingEvent.queuedTimestamp = GetCurrentTimestampInNanoseconds();

    if ((event->flags & SND_SEQ_EVENT_LENGTH_MASK) == SND_SEQ_EVENT_LENGTH_VARIABLE && event->data.ext.ptr != nullptr)
    {
        const unsigned char* data = static_cast<const unsigned char*>(event->data.ext.ptr);
        pendingEvent.data.assign(data, data + event->data.ext.len);
    }

    return 0;
}

// Must be called by the worker with dispatchLock held
int QueueEchoFromVirtualDevice(SessionHandle* sessionHandle, VirtualDeviceInfo* virtualDeviceInfo, snd_seq_event_t* event)
{
    snd_seq_event_t echoEvent = *event;
    snd_seq_ev_set_source(&echoEvent, virtualDeviceInfo->port);
    snd_seq_ev_set_subs(&echoEvent);
    snd_seq_ev_set_direct(&echoEvent);

    return QueuePendingEvent(sessionHandle, virtualDeviceInfo, nullptr, &echoEvent);
}

void ReportDroppedEvents(SessionHandle* sessionHandle, int droppedEventsCount, int lastError)
{
    if (droppedEventsCount == 0)
        return;

    char buffer[256];
    snprintf(buffer, sizeof(buffer), "Failed to send queued data: %d event(s) dropped (%d)", droppedEventsCount, lastError);
    sessionHandle->activityCallback(buffer);
}

void ProcessPendingEvents(SessionHandle* sessionHandle)
{
    int droppedEventsCount = 0;
    int lastError;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->dispatchLock);

        if (sessionHandle->pendingEvents.empty())
            return;

        lastError = FlushPendingEvents(sessionHandle, droppedEventsCount);
    }

    // The activity callback calls managed code, so it's invoked outside of the lock
    ReportDroppedEvents(sessionHandle, droppedEventsCount, lastError);
}

void HandleInputEndpointEvent(SessionHandle* sessionHandle, InputEndpointHandle* inputEndpointHandle, snd_seq_event_t* event)
{
    int64_t timestamp = static_cast<int64_t>(GetCurrentTimestampInNanoseconds());

    if (event->type == SND_SEQ_EVENT_SYSEX)
    {
        if (event->data.ext.len == 0 || event->data.ext.ptr == nullptr)
            return;

        inputEndpointHandle->callback(inputEndpointHandle->callbackContext, static_cast<const unsigned char*>(event->data.ext.ptr), static_cast<int>(event->data.ext.len), timestamp);
        return;
    }

    unsigned char buffer[DecoderBufferSize];

    snd_midi_event_reset_decode(sessionHandle->decoder);
    long bytesCount = snd_midi_event_decode(sessionHandle->decoder, buffer, sizeof(buffer), event);
    if (bytesCount <= 0)
        return;

    inputEndpointHandle->callback(inputEndpointHandle->callbackContext, buffer, static_cast<int>(bytesCount), timestamp);
}

void HandleEvent(SessionHandle* sessionHandle, snd_seq_event_t* event)
{
    int port = event->dest.port;

    if (port == sessionHandle->announcePort)
    {
        HandleAnnounceEvent(sessionHandle, event);
        return;
    }

    InputEndpointHandle* inputEndpointHandle = nullptr;
    int droppedEventsCount = 0;
    int lastError = 0;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->dispatchLock);

        if (sessionHandle->sessionClosed.load())
            return;

        auto virtualDevice = sessionHandle->virtualDevices.find(port);
        if (virtualDevice != sessionHandle->virtualDevices.end())
        {
            VirtualDeviceInfo* virtualDeviceInfo = virtualDevice->second;

            if (virtualDeviceInfo->isMuted.load())
                return;

            if (event->type >= SND_SEQ_EVENT_CLIENT_START && event->type <= SND_SEQ_EVENT_PORT_UNSUBSCRIBED)
                return;

            // Echoes which can't be sent right away are queued to be retried in order
            // once more input is drained, so the worker is never blocked
            int queueResult = QueueEchoFromVirtualDevice(sessionHandle, virtualDeviceInfo, event);
            if (queueResult < 0)
            {
                droppedEventsCount++;
                lastError = queueResult;
            }

            int flushResult = FlushPendingEvents(sessionHandle, droppedEventsCount);
            if (flushResult < 0)
                lastError = flushResult;
        }
        else
        {
            auto inputEndpoint = sessionHandle->inputEndpointsHandles.find(port);
            if (inputEndpoint != sessionHandle->inputEndpointsHandles.end())
            {
                inputEndpointHandle = inputEndpoint->second;
                inputEndpointHandle->references.fetch_add(1);
            }
        }
    }

    // Managed code is called outside of the lock, so callbacks can open or close
    // endpoints and devices; the handle is kept alive by the reference taken above
    ReportDroppedEvents(sessionHandle, droppedEventsCount, lastError);

    if (inputEndpointHandle == nullptr)
        return;

    HandleInputEndpointEvent(sessionHandle, inputEndpointHandle, event);
    ReleaseInputEndpointHandle(inputEndpointHandle);
}

void* SessionThreadRoutine(void* data)
{
    SessionHandle* sessionHandle = static_cast<SessionHandle*>(data);

    int sequencerDescriptorsCount = snd_seq_poll_descriptors_count(sessionHandle->sequencer, POLLIN);
    std::vector<struct pollfd> descriptors(static_cast<size_t>(sequencerDescriptorsCount) + 1);

    snd_seq_poll_descriptors(sessionHandle->sequencer, descriptors.data(), sequencerDescriptorsCount, POLLIN);

    struct pollfd& wakeupDescriptor = descriptors[sequencerDescriptorsCount];
    wakeupDescriptor.fd = sessionHandle->wakeupDescriptor;
    wakeupDescriptor.events = POLLIN;

    while (!sessionHandle->sessionClosed.load())
    {
        int pollTimeout;

        {
            std::lock_guard<std::mutex> lock(sessionHandle->dispatchLock);
            pollTimeout = sessionHandle->pendingEvents.empty() ? -1 : PendingEventsRetryIntervalMs;
        }

        int pollResult = poll(descriptors.data(), descriptors.size(), pollTimeout);
        if (pollResult < 0)
        {
            if (errno != EINTR)
                SleepMilliseconds(1);

            continue;
        }

        if ((wakeupDescriptor.revents & POLLIN) != 0)
            ResetWakeUp(sessionHandle->wakeupDescriptor);

        while (!sessionHandle->sessionClosed.load())
        {
            snd_seq_event_t* event = nullptr;

            int inputResult = snd_seq_event_input(sessionHandle->sequencer, &event);
            if (inputResult == -ENOSPC)
            {
                sessionHandle->activityCallback("Sequencer input buffer overrun");
                continue;
            }

            if (inputResult < 0 || event == nullptr)
                break;

            HandleEvent(sessionHandle, event);
        }

        if (!sessionHandle->sessionClosed.load())
            ProcessPendingEvents(sessionHandle);
    }

    {
        std::lock_guard<std::mutex> lock(sessionHandle->dispatchLock);
        sessionHandle->pendingEvents.clear();
    }

    {
        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        snd_seq_close(sessionHandle->sequencer);
        sessionHandle->sequencer = nullptr;
        sessionHandle->sequencerClosed = true;
    }

    snd_midi_event_free(sessionHandle->decoder);
    sessionHandle->decoder = nullptr;

    return nullptr;
}

void DestroyPartiallyOpenedSession(SessionHandle* sessionHandle)
{
    if (sessionHandle->decoder != nullptr)
        snd_midi_event_free(sessionHandle->decoder);

    if (sessionHandle->wakeupDescriptor >= 0)
        close(sessionHandle->wakeupDescriptor);

    if (sessionHandle->sequencer != nullptr)
        snd_seq_close(sessionHandle->sequencer);

    delete sessionHandle;
}

API_EXPORT SESSION_OPENRESULT OpenSession_Lin(
    const char* name,
    Configuration* configuration,
    InputEndpointCallback inputEndpointCallback,
    OutputEndpointCallback outputEndpointCallback,
    SessionHandle** handle,
    int* errorCode)
{
    *errorCode = 0;

    SessionHandle* sessionHandle = new SessionHandle();

    sessionHandle->activityCallback = configuration->activityCallback;
    sessionHandle->inputEndpointCallback = inputEndpointCallback;
    sessionHandle->outputEndpointCallback = outputEndpointCallback;

    int result = snd_seq_open(&sessionHandle->sequencer, "default", SND_SEQ_OPEN_DUPLEX, SND_SEQ_NONBLOCK);
    if (result < 0)
    {
        *errorCode = -result;
        sessionHandle->sequencer = nullptr;
        DestroyPartiallyOpenedSession(sessionHandle);
        return SESSION_OPENRESULT_FAILEDOPENSEQUENCER;
    }

    result = snd_seq_set_client_name(sessionHandle->sequencer, name);
    if (result < 0)
    {
        *errorCode = -result;
        DestroyPartiallyOpenedSession(sessionHandle);
        return SESSION_OPENRESULT_FAILEDSETCLIENTNAME;
    }

    // Failures are not critical here since default sizes are used then
    snd_seq_set_input_buffer_size(sessionHandle->sequencer, InputBufferSize);
    snd_seq_set_client_pool_input(sessionHandle->sequencer, InputPoolSize);

    sessionHandle->clientId = snd_seq_client_id(sessionHandle->sequencer);

    sessionHandle->announcePort = snd_seq_create_simple_port(
        sessionHandle->sequencer,
        "DryWetMIDI announcements",
        SND_SEQ_PORT_CAP_WRITE | SND_SEQ_PORT_CAP_NO_EXPORT,
        SND_SEQ_PORT_TYPE_APPLICATION);
    if (sessionHandle->announcePort < 0)
    {
        *errorCode = -sessionHandle->announcePort;
        DestroyPartiallyOpenedSession(sessionHandle);
        return SESSION_OPENRESULT_FAILEDCREATEANNOUNCEPORT;
    }

    result = snd_seq_connect_from(sessionHandle->sequencer, sessionHandle->announcePort, SND_SEQ_CLIENT_SYSTEM, SND_SEQ_PORT_SYSTEM_ANNOUNCE);
    if (result < 0)
    {
        *errorCode = -result;
        DestroyPartiallyOpenedSession(sessionHandle);
        return SESSION_OPENRESULT_FAILEDSUBSCRIBEANNOUNCE;
    }

    sessionHandle->wakeupDescriptor = eventfd(0, EFD_NONBLOCK | EFD_CLOEXEC);
    if (sessionHandle->wakeupDescriptor < 0)
    {
        *errorCode = errno;
        DestroyPartiallyOpenedSession(sessionHandle);
        return SESSION_OPENRESULT_FAILEDCREATEWAKEUPEVENT;
    }

    result = snd_midi_event_new(DecoderBufferSize, &sessionHandle->decoder);
    if (result < 0)
    {
        *errorCode = -result;
        sessionHandle->decoder = nullptr;
        DestroyPartiallyOpenedSession(sessionHandle);
        return SESSION_OPENRESULT_FAILEDCREATEDECODER;
    }

    snd_midi_event_no_status(sessionHandle->decoder, 1);

    // Announcements are handled by the worker thread only, so the initial endpoints
    // are cached before any announcement can be handled
    QueryEndpoints(sessionHandle->sequencer, InputEndpointCapabilities, sessionHandle->inputEndpoints);
    QueryEndpoints(sessionHandle->sequencer, OutputEndpointCapabilities, sessionHandle->outputEndpoints);

    result = pthread_create(&sessionHandle->thread, nullptr, SessionThreadRoutine, sessionHandle);
    if (result != 0)
    {
        *errorCode = result;
        DestroyPartiallyOpenedSession(sessionHandle);
        return SESSION_OPENRESULT_FAILEDSTARTTHREAD;
    }

    *handle = sessionHandle;

    return SESSION_OPENRESULT_OK;
}

API_EXPORT SESSION_CLOSERESULT CloseSession(SessionHandle* sessionHandle)
{
    if (sessionHandle->sessionClosed.exchange(true) == true)
        return SESSION_CLOSERESULT_OK;

    WakeUp(sessionHandle->wakeupDescriptor);

    if (pthread_equal(pthread_self(), sessionHandle->thread) != 0)
    {
        // The worker closes the sequencer on exit and doesn't poll the wakeup
        // descriptor anymore once the current callback returns
        close(sessionHandle->wakeupDescriptor);
        sessionHandle->wakeupDescriptor = -1;

        pthread_detach(sessionHandle->thread);
        RetainSessionHandle(sessionHandle);
        return SESSION_CLOSERESULT_OK;
    }

    pthread_join(sessionHandle->thread, nullptr);

    close(sessionHandle->wakeupDescriptor);
    sessionHandle->wakeupDescriptor = -1;

    RetainSessionHandle(sessionHandle);

    return SESSION_CLOSERESULT_OK;
}

/* ================================
   Input device
================================ */

API_EXPORT IN_GETALLINFORESULT GetInputEndpointsInfo(
    Configuration* configuration,
    SessionHandle* sessionHandle,
    InputEndpointInfo*** devicesInfo,
    int* devicesCount,
    int* errorCode)
{
    *errorCode = 0;

    EndpointsSnapshots endpoints;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        if (sessionHandle->sequencerClosed)
        {
            *errorCode = ENODEV;
            return IN_GETALLINFORESULT_FAILEDQUERYSEQUENCER;
        }

        QueryEndpoints(sessionHandle->sequencer, InputEndpointCapabilities, endpoints);
    }

    *devicesCount = static_cast<int>(endpoints.size());

    InputEndpointInfo** result = new InputEndpointInfo*[endpoints.size()];
    int i = 0;

    for (const auto& endpoint : endpoints)
    {
        result[i++] = CreateEndpointInfo<InputEndpointInfo>(endpoint.first, endpoint.second);
    }

    *devicesInfo = result;

    return IN_GETALLINFORESULT_OK;
}

API_EXPORT void FreeInputEndpointsInfo(InputEndpointInfo** devicesInfo, int devicesCount)
{
    delete[] devicesInfo;
}

API_EXPORT IN_GETPROPERTYRESULT GetInputEndpointName(InputEndpointInfo* info, const char** value, int* errorCode)
{
    *errorCode = 0;
    *value = info->name;

    return IN_GETPROPERTYRESULT_OK;
}

API_EXPORT IN_GETPROPERTYRESULT GetInputEndpointId_Lin(InputEndpointInfo* info, const char** value, int* errorCode)
{
    *errorCode = 0;
    *value = info->id;

    return IN_GETPROPERTYRESULT_OK;
}

API_EXPORT IN_OPENRESULT OpenInputEndpoint_Lin(
    InputEndpointInfo* info,
    SessionHandle* sessionHandle,
    BytesReceivedCallback callback,
    ReleaseBytesReceivedCallbackContext releaseCallback,
    void* callbackContext,
    void** handle,
    int* errorCode)
{
    *errorCode = 0;

    std::lock_guard<std::mutex> dispatchLock(sessionHandle->dispatchLock);

    int port;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        if (sessionHandle->sequencerClosed)
        {
            *errorCode = ENODEV;
            return IN_OPENRESULT_FAILEDCREATEPORT;
        }

        port = snd_seq_create_simple_port(
            sessionHandle->sequencer,
            "DryWetMIDI input",
            SND_SEQ_PORT_CAP_WRITE | SND_SEQ_PORT_CAP_SUBS_WRITE | SND_SEQ_PORT_CAP_NO_EXPORT,
            SND_SEQ_PORT_TYPE_APPLICATION);
    }

    if (port < 0)
    {
        *errorCode = -port;
        return IN_OPENRESULT_FAILEDCREATEPORT;
    }

    InputEndpointHandle* inputEndpointHandle = new InputEndpointHandle();
    inputEndpointHandle->sessionHandle = sessionHandle;
    inputEndpointHandle->sourceClient = info->client;
    inputEndpointHandle->sourcePort = info->port;
    inputEndpointHandle->port = port;
    inputEndpointHandle->callback = callback;
    inputEndpointHandle->releaseCallback = releaseCallback;
    inputEndpointHandle->callbackContext = callbackContext;

    sessionHandle->inputEndpointsHandles[port] = inputEndpointHandle;

    *handle = inputEndpointHandle;

    return IN_OPENRESULT_OK;
}

API_EXPORT IN_CLOSERESULT CloseInputEndpoint(void* handle, int* errorCode)
{
    *errorCode = 0;

    InputEndpointHandle* inputEndpointHandle = static_cast<InputEndpointHandle*>(handle);
    SessionHandle* sessionHandle = inputEndpointHandle->sessionHandle;

    IN_CLOSERESULT result = IN_CLOSERESULT_OK;

    {
        std::lock_guard<std::mutex> dispatchLock(sessionHandle->dispatchLock);

        sessionHandle->inputEndpointsHandles.erase(inputEndpointHandle->port);

        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        if (!sessionHandle->sequencerClosed)
        {
            int deleteResult = snd_seq_delete_simple_port(sessionHandle->sequencer, inputEndpointHandle->port);
            if (deleteResult < 0)
            {
                *errorCode = -deleteResult;
                result = IN_CLOSERESULT_FAILEDDELETEPORT;
            }
        }
    }

    // An in-flight dispatch can still refer to the handle, so it's deleted once the dispatch completes
    ReleaseInputEndpointHandle(inputEndpointHandle);

    return result;
}

API_EXPORT IN_GETCURRENTTIMESTAMP GetCurrentTimestamp(SessionHandle* sessionHandle, int64_t* timestamp)
{
    *timestamp = static_cast<int64_t>(GetCurrentTimestampInNanoseconds());
    return IN_GETCURRENTTIMESTAMP_OK;
}

API_EXPORT IN_CONNECTRESULT ConnectToInputEndpoint(void* handle, SessionHandle* sessionHandle, int* errorCode)
{
    *errorCode = 0;

    InputEndpointHandle* inputEndpointHandle = static_cast<InputEndpointHandle*>(handle);
    SessionHandle* pSessionHandle = inputEndpointHandle->sessionHandle;

    std::lock_guard<std::mutex> dispatchLock(pSessionHandle->dispatchLock);
    std::lock_guard<std::mutex> lock(pSessionHandle->sequencerLock);

    if (inputEndpointHandle->connected)
        return IN_CONNECTRESULT_OK;

    if (pSessionHandle->sequencerClosed)
    {
        *errorCode = ENODEV;
        return IN_CONNECTRESULT_FAILEDSUBSCRIBE;
    }

    int result = snd_seq_connect_from(
        pSessionHandle->sequencer,
        inputEndpointHandle->port,
        inputEndpointHandle->sourceClient,
        inputEndpointHandle->sourcePort);
    if (result < 0 && result != -EBUSY)
    {
        *errorCode = -result;
        return IN_CONNECTRESULT_FAILEDSUBSCRIBE;
    }

    inputEndpointHandle->connected = true;

    return IN_CONNECTRESULT_OK;
}

API_EXPORT IN_DISCONNECTRESULT DisconnectFromInputEndpoint(void* handle, int* errorCode)
{
    *errorCode = 0;

    InputEndpointHandle* inputEndpointHandle = static_cast<InputEndpointHandle*>(handle);
    SessionHandle* sessionHandle = inputEndpointHandle->sessionHandle;

    std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

    if (!inputEndpointHandle->connected)
        return IN_DISCONNECTRESULT_OK;

    inputEndpointHandle->connected = false;

    if (sessionHandle->sequencerClosed)
        return IN_DISCONNECTRESULT_OK;

    int result = snd_seq_disconnect_from(
        sessionHandle->sequencer,
        inputEndpointHandle->port,
        inputEndpointHandle->sourceClient,
        inputEndpointHandle->sourcePort);

    // The source port can be removed already, so its subscription doesn't exist anymore
    if (result < 0 && result != -ENOENT && result != -ENXIO && result != -EINVAL)
    {
        *errorCode = -result;
        return IN_DISCONNECTRESULT_FAILEDUNSUBSCRIBE;
    }

    return IN_DISCONNECTRESULT_OK;
}

/* ================================
   Output device
================================ */

API_EXPORT OUT_GETALLINFORESULT GetOutputEndpointsInfo_Lin(
    Configuration* configuration,
    SessionHandle* sessionHandle,
    OutputEndpointInfo*** devicesInfo,
    int* devicesCount,
    int* errorCode)
{
    *errorCode = 0;

    EndpointsSnapshots endpoints;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        if (sessionHandle->sequencerClosed)
        {
            *errorCode = ENODEV;
            return OUT_GETALLINFORESULT_FAILEDQUERYSEQUENCER;
        }

        QueryEndpoints(sessionHandle->sequencer, OutputEndpointCapabilities, endpoints);
    }

    *devicesCount = static_cast<int>(endpoints.size());

    OutputEndpointInfo** result = new OutputEndpointInfo*[endpoints.size()];
    int i = 0;

    for (const auto& endpoint : endpoints)
    {
        result[i++] = CreateEndpointInfo<OutputEndpointInfo>(endpoint.first, endpoint.second);
    }

    *devicesInfo = result;

    return OUT_GETALLINFORESULT_OK;
}

API_EXPORT void FreeOutputEndpointsInfo(OutputEndpointInfo** devicesInfo, int devicesCount)
{
    delete[] devicesInfo;
}

API_EXPORT OUT_GETPROPERTYRESULT GetOutputEndpointName(OutputEndpointInfo* info, const char** value, int* errorCode)
{
    *errorCode = 0;
    *value = info->name;

    return OUT_GETPROPERTYRESULT_OK;
}

API_EXPORT OUT_GETPROPERTYRESULT GetOutputEndpointId_Lin(OutputEndpointInfo* info, const char** value, int* errorCode)
{
    *errorCode = 0;
    *value = info->id;

    return OUT_GETPROPERTYRESULT_OK;
}

API_EXPORT OUT_OPENRESULT OpenOutputEndpoint_Lin(OutputEndpointInfo* info, SessionHandle* sessionHandle, void** handle, int* errorCode)
{
    *errorCode = 0;

    snd_midi_event_t* encoder = nullptr;

    int result = snd_midi_event_new(ShortEventEncoderBufferSize, &encoder);
    if (result < 0)
    {
        *errorCode = -result;
        return OUT_OPENRESULT_FAILEDCREATEENCODER;
    }

    std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

    if (sessionHandle->sequencerClosed)
    {
        snd_midi_event_free(encoder);
        *errorCode = ENODEV;
        return OUT_OPENRESULT_FAILEDCREATEPORT;
    }

    int port = snd_seq_create_simple_port(
        sessionHandle->sequencer,
        "DryWetMIDI output",
        SND_SEQ_PORT_CAP_READ | SND_SEQ_PORT_CAP_SUBS_READ | SND_SEQ_PORT_CAP_NO_EXPORT,
        SND_SEQ_PORT_TYPE_APPLICATION);
    if (port < 0)
    {
        snd_midi_event_free(encoder);
        *errorCode = -port;
        return OUT_OPENRESULT_FAILEDCREATEPORT;
    }

    // Hardware ports open the underlying device on subscription only,
    // so the output port is connected to the destination right away
    result = snd_seq_connect_to(sessionHandle->sequencer, port, info->client, info->port);
    if (result < 0)
    {
        snd_seq_delete_simple_port(sessionHandle->sequencer, port);
        snd_midi_event_free(encoder);
        *errorCode = -result;
        return OUT_OPENRESULT_FAILEDSUBSCRIBE;
    }

    OutputEndpointHandle* outputEndpointHandle = new OutputEndpointHandle();
    outputEndpointHandle->sessionHandle = sessionHandle;
    outputEndpointHandle->port = port;
    outputEndpointHandle->encoder = encoder;
    outputEndpointHandle->isSessionDestination = info->client == sessionHandle->clientId;

    *handle = outputEndpointHandle;

    return OUT_OPENRESULT_OK;
}

API_EXPORT OUT_CLOSERESULT CloseOutputEndpoint(void* handle, int* errorCode)
{
    *errorCode = 0;

    OutputEndpointHandle* outputEndpointHandle = static_cast<OutputEndpointHandle*>(handle);
    SessionHandle* sessionHandle = outputEndpointHandle->sessionHandle;

    OUT_CLOSERESULT result = OUT_CLOSERESULT_OK;

    {
        std::lock_guard<std::mutex> dispatchLock(sessionHandle->dispatchLock);

        // Queued events of the endpoint must not be sent from another endpoint which can get the same port later
        auto& pendingEvents = sessionHandle->pendingEvents;
        pendingEvents.erase(
            std::remove_if(
                pendingEvents.begin(),
                pendingEvents.end(),
                [outputEndpointHandle](const PendingEvent& pendingEvent) { return pendingEvent.outputEndpointHandle == outputEndpointHandle; }),
            pendingEvents.end());

        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        if (!sessionHandle->sequencerClosed)
        {
            int deleteResult = snd_seq_delete_simple_port(sessionHandle->sequencer, outputEndpointHandle->port);
            if (deleteResult < 0)
            {
                *errorCode = -deleteResult;
                result = OUT_CLOSERESULT_FAILEDDELETEPORT;
            }
        }
    }

    snd_midi_event_free(outputEndpointHandle->encoder);
    delete outputEndpointHandle;

    return result;
}

int GetShortEventSize(unsigned char statusByte)
{
    if (statusByte < 0xF0)
    {
        unsigned char messageType = statusByte & 0xF0;
        return messageType == 0xC0 || messageType == 0xD0 ? 2 : 3;
    }

    switch (statusByte)
    {
    case 0xF1:
    case 0xF3:
        return 2;
    case 0xF2:
        return 3;
    }

    return 1;
}

// Must be called with dispatchLock held
bool HasPendingEvents(SessionHandle* sessionHandle, OutputEndpointHandle* outputEndpointHandle)
{
    const auto& pendingEvents = sessionHandle->pendingEvents;

    return std::any_of(
        pendingEvents.begin(),
        pendingEvents.end(),
        [outputEndpointHandle](const PendingEvent& pendingEvent) { return pendingEvent.outputEndpointHandle == outputEndpointHandle; });
}

// The worker drains the session's own input, so it can't wait for memory pools to be freed
// (e.g. when sending to a virtual device of the session from a callback); events which can't
// be sent right away are queued then to be sent in order by the worker once input is drained
int SendEventFromOutputEndpoint(SessionHandle* sessionHandle, OutputEndpointHandle* outputEndpointHandle, snd_seq_event_t* event)
{
    int requiredInputCellsCount = outputEndpointHandle->isSessionDestination ? GetEventCellsCount(event) : 0;

    if (pthread_equal(pthread_self(), sessionHandle->thread) == 0)
    {
        {
            std::lock_guard<std::mutex> lock(sessionHandle->dispatchLock);

            // Events of the endpoint queued by the worker must be sent first, so the event is queued
            // behind them; the queue is not empty then, so the worker keeps retrying it without a wake-up
            if (HasPendingEvents(sessionHandle, outputEndpointHandle))
                return QueuePendingEvent(sessionHandle, nullptr, outputEndpointHandle, event);
        }

        return SendEvent(sessionHandle, event, MaxSendAttemptsCount, requiredInputCellsCount);
    }

    std::lock_guard<std::mutex> lock(sessionHandle->dispatchLock);

    if (sessionHandle->pendingEvents.empty())
    {
        int result = SendEvent(sessionHandle, event, 1, requiredInputCellsCount);
        if (!IsSendRetryable(result))
            return result;
    }

    return QueuePendingEvent(sessionHandle, nullptr, outputEndpointHandle, event);
}

API_EXPORT OUT_SENDSHORTRESULT SendShortEventToOutputEndpoint(void* handle, SessionHandle* sessionHandle, int message, int* errorCode)
{
    *errorCode = 0;

    OutputEndpointHandle* outputEndpointHandle = static_cast<OutputEndpointHandle*>(handle);
    SessionHandle* pSessionHandle = outputEndpointHandle->sessionHandle;

    unsigned char data[3];
    data[0] = static_cast<unsigned char>(message & 0xFF);
    data[1] = static_cast<unsigned char>((message >> 8) & 0xFF);
    data[2] = static_cast<unsigned char>((message >> 16) & 0xFF);

    int dataSize = GetShortEventSize(data[0]);

    snd_seq_event_t event;
    snd_seq_ev_clear(&event);

    {
        std::lock_guard<std::mutex> lock(pSessionHandle->sequencerLock);

        snd_midi_event_reset_encode(outputEndpointHandle->encoder);
        long encodedBytesCount = snd_midi_event_encode(outputEndpointHandle->encoder, data, dataSize, &event);
        if (encodedBytesCount < 0 || event.type == SND_SEQ_EVENT_NONE)
        {
            *errorCode = encodedBytesCount < 0 ? static_cast<int>(-encodedBytesCount) : 0;
            return OUT_SENDSHORTRESULT_FAILEDENCODE;
        }
    }

    snd_seq_ev_set_source(&event, outputEndpointHandle->port);
    snd_seq_ev_set_subs(&event);
    snd_seq_ev_set_direct(&event);

    int result = SendEventFromOutputEndpoint(pSessionHandle, outputEndpointHandle, &event);
    if (result < 0)
    {
        *errorCode = -result;
        return OUT_SENDSHORTRESULT_FAILEDSEND;
    }

    return OUT_SENDSHORTRESULT_OK;
}

API_EXPORT OUT_SENDSYSEXRESULT SendSysExEventToOutputEndpoint_Lin(void* handle, unsigned char* data, uint32_t dataSize, int* errorCode)
{
    *errorCode = 0;

    if (data == nullptr || dataSize == 0)
        return OUT_SENDSYSEXRESULT_INVALIDSYSEXDATA;

    OutputEndpointHandle* outputEndpointHandle = static_cast<OutputEndpointHandle*>(handle);
    SessionHandle* sessionHandle = outputEndpointHandle->sessionHandle;

    // Large messages are split into chunks to fit into sequencer memory pools;
    // receivers get the first chunk starting with 0xF0 and the last one ending with 0xF7
    for (uint32_t offset = 0; offset < dataSize; offset += SysExChunkSize)
    {
        uint32_t chunkSize = std::min<uint32_t>(SysExChunkSize, dataSize - offset);

        snd_seq_event_t event;
        snd_seq_ev_clear(&event);
        snd_seq_ev_set_sysex(&event, chunkSize, data + offset);
        snd_seq_ev_set_source(&event, outputEndpointHandle->port);
        snd_seq_ev_set_subs(&event);
        snd_seq_ev_set_direct(&event);

        int result = SendEventFromOutputEndpoint(sessionHandle, outputEndpointHandle, &event);
        if (result < 0)
        {
            *errorCode = -result;
            return OUT_SENDSYSEXRESULT_FAILEDSEND;
        }
    }

    return OUT_SENDSYSEXRESULT_OK;
}

/* ================================
   Virtual device
================================ */

API_EXPORT VIRTUAL_OPENRESULT OpenVirtualDevice_Lin(
    const char* name,
    Configuration* configuration,
    SessionHandle* sessionHandle,
    VirtualDeviceInfo** info,
    int* errorCode)
{
    *errorCode = 0;

    std::lock_guard<std::mutex> dispatchLock(sessionHandle->dispatchLock);

    int port;
    std::string clientName;

    {
        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        if (sessionHandle->sequencerClosed)
        {
            *errorCode = ENODEV;
            return VIRTUAL_OPENRESULT_FAILEDCREATEPORT;
        }

        port = snd_seq_create_simple_port(
            sessionHandle->sequencer,
            name,
            SND_SEQ_PORT_CAP_READ | SND_SEQ_PORT_CAP_SUBS_READ | SND_SEQ_PORT_CAP_WRITE | SND_SEQ_PORT_CAP_SUBS_WRITE | SND_SEQ_PORT_CAP_DUPLEX,
            SND_SEQ_PORT_TYPE_MIDI_GENERIC | SND_SEQ_PORT_TYPE_APPLICATION);
        if (port < 0)
        {
            *errorCode = -port;
            return VIRTUAL_OPENRESULT_FAILEDCREATEPORT;
        }

        snd_seq_client_info_t* clientInfo;
        snd_seq_client_info_alloca(&clientInfo);

        if (snd_seq_get_client_info(sessionHandle->sequencer, clientInfo) >= 0)
            clientName = snd_seq_client_info_get_name(clientInfo);
    }

    VirtualDeviceInfo* virtualDeviceInfo = new VirtualDeviceInfo();
    virtualDeviceInfo->sessionHandle = sessionHandle;
    virtualDeviceInfo->port = port;

    virtualDeviceInfo->inputEndpointInfo = new InputEndpointInfo();
    InitializeEndpointInfo(virtualDeviceInfo->inputEndpointInfo, sessionHandle->clientId, port, name, clientName.c_str());

    virtualDeviceInfo->outputEndpointInfo = new OutputEndpointInfo();
    InitializeEndpointInfo(virtualDeviceInfo->outputEndpointInfo, sessionHandle->clientId, port, name, clientName.c_str());

    sessionHandle->virtualDevices[port] = virtualDeviceInfo;

    *info = virtualDeviceInfo;

    return VIRTUAL_OPENRESULT_OK;
}

API_EXPORT VIRTUAL_CLOSERESULT CloseVirtualDevice(VirtualDeviceInfo* info, int* errorCode)
{
    *errorCode = 0;

    SessionHandle* sessionHandle = info->sessionHandle;

    {
        std::lock_guard<std::mutex> dispatchLock(sessionHandle->dispatchLock);
        std::lock_guard<std::mutex> lock(sessionHandle->sequencerLock);

        if (!sessionHandle->sequencerClosed)
        {
            int deleteResult = snd_seq_delete_simple_port(sessionHandle->sequencer, info->port);
            if (deleteResult < 0)
            {
                *errorCode = -deleteResult;
                return VIRTUAL_CLOSERESULT_FAILEDDELETEPORT;
            }
        }

        sessionHandle->virtualDevices.erase(info->port);

        // Echoes of the device must not be sent from another device which can get the same port later
        auto& pendingEvents = sessionHandle->pendingEvents;
        pendingEvents.erase(
            std::remove_if(
                pendingEvents.begin(),
                pendingEvents.end(),
                [info](const PendingEvent& pendingEvent) { return pendingEvent.virtualDeviceInfo == info; }),
            pendingEvents.end());
    }

    // Endpoints infos are owned by the endpoints of the virtual device
    delete info;

    return VIRTUAL_CLOSERESULT_OK;
}

API_EXPORT InputEndpointInfo* GetInputEndpointInfoFromVirtualDevice(VirtualDeviceInfo* info)
{
    return info->inputEndpointInfo;
}

API_EXPORT OutputEndpointInfo* GetOutputEndpointInfoFromVirtualDevice(VirtualDeviceInfo* info)
{
    return info->outputEndpointInfo;
}

API_EXPORT VIRTUAL_MUTERESULT MuteVirtualDevice(
    VirtualDeviceInfo* info,
    Configuration* configuration)
{
    info->isMuted.store(true);

    return VIRTUAL_MUTERESULT_OK;
}

API_EXPORT VIRTUAL_UNMUTERESULT UnmuteVirtualDevice(
    VirtualDeviceInfo* info,
    Configuration* configuration)
{
    info->isMuted.store(false);

    return VIRTUAL_UNMUTERESULT_OK;
}
