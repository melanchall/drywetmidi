using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Multimedia;
using Melanchall.DryWetMidi.Tests.Attributes;
using Melanchall.DryWetMidi.Tests.Utilities;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Melanchall.DryWetMidi.Tests.Multimedia
{
    [TestFixture]
    public sealed partial class MidiDevicesSessionTests
    {
        #region Nested classes

        private sealed class EndpointCallbacksCounter
        {
            private int _inputEndpointsAddedCount;
            private int _inputEndpointsRemovedCount;
            private int _outputEndpointsAddedCount;
            private int _outputEndpointsRemovedCount;

            public EndpointCallbacksCounter()
            {
                InputEndpointCallback = OnInputEndpointCallback;
                OutputEndpointCallback = OnOutputEndpointCallback;
            }

            public MidiDevicesSessionApi.InputEndpointCallback InputEndpointCallback { get; }

            public MidiDevicesSessionApi.OutputEndpointCallback OutputEndpointCallback { get; }

            public int TotalCount =>
                Volatile.Read(ref _inputEndpointsAddedCount) +
                Volatile.Read(ref _inputEndpointsRemovedCount) +
                Volatile.Read(ref _outputEndpointsAddedCount) +
                Volatile.Read(ref _outputEndpointsRemovedCount);

            public bool AddedOperationsReceived =>
                Volatile.Read(ref _inputEndpointsAddedCount) > 0 &&
                Volatile.Read(ref _outputEndpointsAddedCount) > 0;

            public bool RemovedOperationsReceived =>
                Volatile.Read(ref _inputEndpointsRemovedCount) > 0 &&
                Volatile.Read(ref _outputEndpointsRemovedCount) > 0;

            public void Reset()
            {
                Interlocked.Exchange(ref _inputEndpointsAddedCount, 0);
                Interlocked.Exchange(ref _inputEndpointsRemovedCount, 0);
                Interlocked.Exchange(ref _outputEndpointsAddedCount, 0);
                Interlocked.Exchange(ref _outputEndpointsRemovedCount, 0);
            }

            public override string ToString()
            {
                return $"input added: {Volatile.Read(ref _inputEndpointsAddedCount)}, " +
                    $"input removed: {Volatile.Read(ref _inputEndpointsRemovedCount)}, " +
                    $"output added: {Volatile.Read(ref _outputEndpointsAddedCount)}, " +
                    $"output removed: {Volatile.Read(ref _outputEndpointsRemovedCount)}";
            }

            private void OnInputEndpointCallback(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
            {
                if (operation == MidiDevicesSessionApi.SESSION_CALLBACKOPERATION.SESSION_CALLBACKOPERATION_ENDPOINTADDED)
                    Interlocked.Increment(ref _inputEndpointsAddedCount);
                else
                    Interlocked.Increment(ref _inputEndpointsRemovedCount);

                InputEndpointApi.Api_DeleteEndpointInfo(info);
            }

            private void OnOutputEndpointCallback(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
            {
                if (operation == MidiDevicesSessionApi.SESSION_CALLBACKOPERATION.SESSION_CALLBACKOPERATION_ENDPOINTADDED)
                    Interlocked.Increment(ref _outputEndpointsAddedCount);
                else
                    Interlocked.Increment(ref _outputEndpointsRemovedCount);

                OutputEndpointApi.Api_DeleteEndpointInfo(info);
            }
        }

        #endregion

        #region Delegates

        private delegate IntPtr CreateSessionHandleDelegate(
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback,
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback,
            int waitAfterSessionCreatedMs);

        #endregion

        #region Test methods

#if TEST
        [Test]
        public void CheckMidiDevicesSession_DisposeManually([Values(0, 50, 5000)] int waitAfterSessionCreatedMs)
        {
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback = InputEndpointCallback;
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback = OutputEndpointCallback;

            CheckMidiDevicesSession_DisposeManually(CreateSessionHandle, inputEndpointCallback, outputEndpointCallback, waitAfterSessionCreatedMs);
        }

        [Test]
        public void CheckMidiDevicesSession_AbandonAndWaitForFinalizer([Values(0, 50, 5000)] int waitAfterSessionCreatedMs)
        {
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback = InputEndpointCallback;
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback = OutputEndpointCallback;

            CheckMidiDevicesSession_AbandonAndWaitForFinalizer(CreateSessionHandle, inputEndpointCallback, outputEndpointCallback, waitAfterSessionCreatedMs);
        }

        [Test]
        public void CheckMidiDevicesSession_CloseViaApi([Values(0, 50, 5000)] int waitAfterSessionCreatedMs)
        {
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback = InputEndpointCallback;
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback = OutputEndpointCallback;

            var sessionHandle = CreateSessionHandle(inputEndpointCallback, outputEndpointCallback, waitAfterSessionCreatedMs);
            var result = MidiDevicesSessionApi.Api_CloseSession(sessionHandle);
            ClassicAssert.AreEqual(
                MidiDevicesSessionApi.SESSION_CLOSERESULT.SESSION_CLOSERESULT_OK,
                result,
                "Session was not closed successfully.");
        }

        [Test]
        [MacOnly]
        public void CheckMidiDevicesSession_RepeatedCloseStopsWorkerThread()
        {
            for (var i = 0; i < 5; i++)
            {
                var sessionHandle = CreateSessionHandle(InputEndpointCallback, OutputEndpointCallback, 0);

                var workerStarted = WaitOperations.Wait(
                    () => MidiDevicesSessionApi.Api_IsSessionWorkerThreadRunning_Mac(sessionHandle),
                    TimeSpan.FromSeconds(5));
                if (!workerStarted)
                {
                    var workerState = MidiDevicesSessionApi.Api_GetSessionWorkerDiagnostics_Mac(
                        sessionHandle,
                        out var clientCreationStatus);

                    ClassicAssert.Fail(
                        $"Session worker thread did not appear after opening the session. " +
                        $"Worker state: {workerState}; client creation status: {clientCreationStatus}; " +
                        $"run loop returned: {workerState.HasFlag(MidiDevicesSessionApi.SESSION_WORKERSTATE_MAC.SESSION_WORKERSTATE_MAC_RUNLOOPRETURNED)}.");
                }

                ClassicAssert.AreEqual(
                    MidiDevicesSessionApi.SESSION_CLOSERESULT.SESSION_CLOSERESULT_OK,
                    MidiDevicesSessionApi.Api_CloseSession(sessionHandle),
                    "Session was not closed successfully.");
                ClassicAssert.IsTrue(
                    WaitOperations.Wait(() => !MidiDevicesSessionApi.Api_IsSessionWorkerThreadRunning_Mac(sessionHandle), TimeSpan.FromSeconds(5)),
                    "Session worker thread remained after closing the session.");

                ClassicAssert.AreEqual(
                    MidiDevicesSessionApi.SESSION_CLOSERESULT.SESSION_CLOSERESULT_OK,
                    MidiDevicesSessionApi.Api_CloseSession(sessionHandle),
                    "Closing the session a second time did not succeed.");
            }
        }

        [Test]
        [MacOnly]
        [VirtualDeviceApiRequired]
        public void CheckMidiDevicesSession_CloseFromEndpointCallback()
        {
            using (var callbackCompleted = new ManualResetEventSlim())
            {
                var testThreadId = Thread.CurrentThread.ManagedThreadId;
                var callbackThreadId = 0;
                var closeStarted = 0;
                var closeResult = MidiDevicesSessionApi.SESSION_CLOSERESULT.SESSION_CLOSERESULT_THREADEXITTIMEOUT;
                var sessionHandle = IntPtr.Zero;

                void CloseSessionFromCallback(MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
                {
                    if (operation != MidiDevicesSessionApi.SESSION_CALLBACKOPERATION.SESSION_CALLBACKOPERATION_ENDPOINTADDED ||
                        Interlocked.Exchange(ref closeStarted, 1) != 0)
                    {
                        return;
                    }

                    callbackThreadId = Thread.CurrentThread.ManagedThreadId;
                    closeResult = MidiDevicesSessionApi.Api_CloseSession(sessionHandle);
                    callbackCompleted.Set();
                }

                MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback =
                    (_, operation) => CloseSessionFromCallback(operation);
                MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback =
                    (_, operation) => CloseSessionFromCallback(operation);

                var openResult = MidiDevicesSessionApi.Api_OpenSession(
                    Guid.NewGuid().ToString(),
                    MidiConfiguration.GetConfigurationHandle(),
                    inputEndpointCallback,
                    outputEndpointCallback,
                    out sessionHandle,
                    out _);

                ClassicAssert.AreEqual(
                    MidiDevicesSessionApi.SESSION_OPENRESULT.SESSION_OPENRESULT_OK,
                    openResult,
                    "Session was not opened successfully.");

                try
                {
                    using (var virtualDevice = VirtualDevice.Create(Guid.NewGuid().ToString()))
                    {
                        ClassicAssert.IsTrue(
                            callbackCompleted.Wait(TimeSpan.FromSeconds(5)),
                            "Session was not closed from an endpoint-added callback.");
                    }

                    ClassicAssert.AreNotEqual(
                        testThreadId,
                        callbackThreadId,
                        "Endpoint callback did not run on a separate worker thread.");
                    ClassicAssert.AreEqual(
                        MidiDevicesSessionApi.SESSION_CLOSERESULT.SESSION_CLOSERESULT_OK,
                        closeResult,
                        "Session was not closed successfully from the endpoint callback.");
                }
                finally
                {
                    MidiDevicesSessionApi.Api_CloseSession(sessionHandle);
                    GC.KeepAlive(inputEndpointCallback);
                    GC.KeepAlive(outputEndpointCallback);
                }
            }
        }

        [Test]
        public void CheckMidiDevicesSession_SessionAndConfigurationDisposeOrder(
            [Values(0, 50, 5000)] int waitAfterConfigurationCreatedMs,
            [Values(0, 50, 5000)] int waitAfterSessionCreatedMs,
            [Values] bool disposeConfigurationFirst)
        {
            var checkpoints = new TestCheckpoints();

            //

            MidiConfigurationApi.NativeApiActivityCallback nativeApiActivityCallback = NativeApiActivityCallback;

            var getConfigurationResult = MidiConfigurationApi.Api_GetConfiguration(
                true,
                false,
                nativeApiActivityCallback,
                out var configurationRawHandle,
                out _);

            ClassicAssert.AreEqual(
                MidiConfigurationApi.CONFIGURATION_GETRESULT.CONFIGURATION_GETRESULT_OK,
                getConfigurationResult,
                "Configuration was not retrieved successfully.");

            if (waitAfterConfigurationCreatedMs > 0)
                WaitOperations.Wait(waitAfterConfigurationCreatedMs);

            var configurationHandle = new MidiConfigurationHandle(configurationRawHandle)
            {
                TestCheckpoints = checkpoints
            };

            //

            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback = InputEndpointCallback;
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback = OutputEndpointCallback;

            var openSessionResult = MidiDevicesSessionApi.Api_OpenSession(
                Guid.NewGuid().ToString(),
                configurationHandle,
                inputEndpointCallback,
                outputEndpointCallback,
                out var sessionRawHandle,
                out _);

            ClassicAssert.AreEqual(
                MidiDevicesSessionApi.SESSION_OPENRESULT.SESSION_OPENRESULT_OK,
                openSessionResult,
                "Session was not opened successfully.");

            if (waitAfterSessionCreatedMs > 0)
                WaitOperations.Wait(waitAfterSessionCreatedMs);

            var sessionHandle = new MidiDevicesSessionHandle(sessionRawHandle)
            {
                TestCheckpoints = checkpoints
            };

            //

            checkpoints.CheckCheckpointsAreNotReached(
                MidiDevicesSessionCheckpointNames.ReleaseHandleEntered,
                MidiDevicesSessionCheckpointNames.CloseSessionInReleaseHandle,
                MidiConfigurationCheckpointNames.ReleaseHandleEntered,
                MidiConfigurationCheckpointNames.CleanupConfigurationInReleaseHandle);

            //

            Action disposeConfiguration = () =>
            {
                configurationHandle.Dispose();
                checkpoints.CheckCheckpointsReached(
                    MidiConfigurationCheckpointNames.ReleaseHandleEntered,
                    MidiConfigurationCheckpointNames.CleanupConfigurationInReleaseHandle);
                ClassicAssert.IsTrue(configurationHandle.IsClosed, "Configuration handle is not closed after disposing.");
            };

            Action disposeSession = () =>
            {
                sessionHandle.Dispose();
                checkpoints.CheckCheckpointsReached(
                    MidiDevicesSessionCheckpointNames.ReleaseHandleEntered,
                    MidiDevicesSessionCheckpointNames.CloseSessionInReleaseHandle);
                ClassicAssert.IsTrue(sessionHandle.IsClosed, "Session handle is not closed after disposing.");
            };

            if (disposeConfigurationFirst)
            {
                disposeConfiguration();
                disposeSession();
            }
            else
            {
                disposeSession();
                disposeConfiguration();
            }
        }
#endif

        [Test]
        [VirtualDeviceApiRequired]
        public void CheckMidiDevicesSession_EndpointCallbacksNotInvokedAfterClose([Values(1, 3, 5)] int sessionsCount)
        {
            var closedSessionsCallbacksCounters = new List<EndpointCallbacksCounter>();

            for (var i = 0; i < sessionsCount; i++)
            {
                var callbacksCounter = new EndpointCallbacksCounter();

                using (OpenSessionAndWaitForInitialEnumeration(callbacksCounter.InputEndpointCallback, callbacksCounter.OutputEndpointCallback))
                {
                    AddAndRemoveVirtualDevice(callbacksCounter);
                    CheckClosedSessionsCallbacksNotInvoked(closedSessionsCallbacksCounters);
                }

                callbacksCounter.Reset();
                closedSessionsCallbacksCounters.Add(callbacksCounter);
            }

            var controlCallbacksCounter = new EndpointCallbacksCounter();

            using (OpenSessionAndWaitForInitialEnumeration(controlCallbacksCounter.InputEndpointCallback, controlCallbacksCounter.OutputEndpointCallback))
            {
                AddAndRemoveVirtualDevice(controlCallbacksCounter);
            }

            CheckClosedSessionsCallbacksNotInvoked(closedSessionsCallbacksCounters);
        }

        [Test]
        [VirtualDeviceApiRequired]
        public void CheckMidiDevicesSession_CollectedEndpointCallbacksNotInvokedAfterClose()
        {
            var abandonedCallbacksInvocationsCount = new StrongBox<int>();
            var abandonedCallbacksReferences = OpenAndCloseSessionWithAbandonedCallbacks(abandonedCallbacksInvocationsCount);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            foreach (var abandonedCallbackReference in abandonedCallbacksReferences)
            {
                ClassicAssert.IsFalse(abandonedCallbackReference.IsAlive, "Endpoint callback of the closed session was not collected.");
            }

            var controlCallbacksCounter = new EndpointCallbacksCounter();

            using (OpenSessionAndWaitForInitialEnumeration(controlCallbacksCounter.InputEndpointCallback, controlCallbacksCounter.OutputEndpointCallback))
            {
                AddAndRemoveVirtualDevice(controlCallbacksCounter);
            }

            ClassicAssert.AreEqual(
                0,
                Volatile.Read(ref abandonedCallbacksInvocationsCount.Value),
                "Collected endpoint callbacks of the closed session were invoked.");
        }

        [Test]
        [WinOnly]
        [VirtualDeviceApiRequired]
        public void CheckMidiDevicesSession_CloseWhileEndpointCallbackCallsNativeApi()
        {
            var timeout = DevicesUtilities.EndpointsSearchTimeout;
            var closeTimeout = TimeSpan.FromSeconds(30);

            using (var callbackEntered = new ManualResetEventSlim())
            using (var closeStarted = new ManualResetEventSlim())
            {
                var callbackStarted = 0;
                var getEndpointNameResult = (InputEndpointApi.IN_GETPROPERTYRESULT?)null;

                MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback = (info, operation) =>
                {
                    try
                    {
                        if (operation != MidiDevicesSessionApi.SESSION_CALLBACKOPERATION.SESSION_CALLBACKOPERATION_ENDPOINTADDED ||
                            Interlocked.Exchange(ref callbackStarted, 1) != 0)
                        {
                            return;
                        }

                        callbackEntered.Set();
                        closeStarted.Wait(timeout);

                        // Give the session close time to start waiting for the in-flight callback
                        Thread.Sleep(500);

                        getEndpointNameResult = InputEndpointApi.Api_GetEndpointName(info, out _, out _);
                    }
                    finally
                    {
                        InputEndpointApi.Api_DeleteEndpointInfo(info);
                    }
                };
                MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback = (info, _) =>
                    OutputEndpointApi.Api_DeleteEndpointInfo(info);

                var sessionHandle = OpenSessionAndWaitForInitialEnumeration(inputEndpointCallback, outputEndpointCallback);

                using (VirtualDevice.Create(Guid.NewGuid().ToString()))
                {
                    ClassicAssert.IsTrue(
                        callbackEntered.Wait(timeout),
                        $"Endpoint added callback was not invoked for {timeout}.");

                    var closeTask = Task.Run(() => sessionHandle.Dispose());
                    closeStarted.Set();

                    ClassicAssert.IsTrue(
                        closeTask.Wait(closeTimeout),
                        $"Session was not closed for {closeTimeout} while an endpoint callback was calling native API.");
                }

                ClassicAssert.IsTrue(sessionHandle.IsClosed, "Session handle is not closed after disposing.");
                ClassicAssert.AreEqual(
                    InputEndpointApi.IN_GETPROPERTYRESULT.IN_GETPROPERTYRESULT_OK,
                    getEndpointNameResult,
                    "Endpoint name was not retrieved from the in-flight endpoint callback.");

                GC.KeepAlive(inputEndpointCallback);
                GC.KeepAlive(outputEndpointCallback);
            }
        }

        #endregion

        #region Private methods

#if TEST
        private void CheckMidiDevicesSession_DisposeManually(
            CreateSessionHandleDelegate createSessionHandle,
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback,
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback,
            int waitAfterSessionCreatedMs)
        {
            var checkpoints = new TestCheckpoints();

            var rawHandle = createSessionHandle(inputEndpointCallback, outputEndpointCallback, waitAfterSessionCreatedMs);
            var handle = new MidiDevicesSessionHandle(rawHandle);
            handle.TestCheckpoints = checkpoints;

            checkpoints.CheckCheckpointsAreNotReached(
                MidiDevicesSessionCheckpointNames.ReleaseHandleEntered,
                MidiDevicesSessionCheckpointNames.CloseSessionInReleaseHandle);

            handle.Dispose();

            checkpoints.CheckCheckpointsReached(
                MidiDevicesSessionCheckpointNames.ReleaseHandleEntered,
                MidiDevicesSessionCheckpointNames.CloseSessionInReleaseHandle);
            
            ClassicAssert.IsTrue(handle.IsClosed, "Handle is not closed after disposing.");
        }

        private void CheckMidiDevicesSession_AbandonAndWaitForFinalizer(
            CreateSessionHandleDelegate createSessionHandle,
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback,
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback,
            int waitAfterSessionCreatedMs)
        {
            var checkpoints = new TestCheckpoints();

            CreateAndAbandonMidiDevicesSession(
                checkpoints,
                createSessionHandle,
                inputEndpointCallback,
                outputEndpointCallback,
                waitAfterSessionCreatedMs);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            checkpoints.CheckCheckpointsReached(
                MidiDevicesSessionCheckpointNames.ReleaseHandleEntered,
                MidiDevicesSessionCheckpointNames.CloseSessionInReleaseHandle);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void CreateAndAbandonMidiDevicesSession(
            TestCheckpoints checkpoints,
            CreateSessionHandleDelegate createSessionHandle,
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback,
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback,
            int waitAfterSessionCreatedMs)
        {
            var rawHandle = createSessionHandle(inputEndpointCallback, outputEndpointCallback, waitAfterSessionCreatedMs);
            var handle = new MidiDevicesSessionHandle(rawHandle);
            handle.TestCheckpoints = checkpoints;

            // Don't dispose - let it go out of scope
            // Finalizer will run eventually
        }
#endif

        private static MidiDevicesSessionHandle OpenSessionAndWaitForInitialEnumeration(
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback,
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback)
        {
            var sessionHandle = new MidiDevicesSessionHandle(CreateSessionHandle(inputEndpointCallback, outputEndpointCallback, 0));

            // Endpoints info retrieval waits for the initial endpoints enumeration
            // so endpoint added/removed callbacks are enabled after it returns
            var getEndpointsInfoResult = InputEndpointApi.Api_GetEndpointsInfo(
                MidiConfiguration.GetConfigurationHandle(),
                sessionHandle,
                out var endpointsInfo,
                out var endpointsCount,
                out _);

            ClassicAssert.AreEqual(
                InputEndpointApi.IN_GETALLINFORESULT.IN_GETALLINFORESULT_OK,
                getEndpointsInfoResult,
                "Input endpoints info was not retrieved successfully.");

            for (var i = 0; i < endpointsCount; i++)
            {
                InputEndpointApi.Api_DeleteEndpointInfo(Marshal.ReadIntPtr(endpointsInfo, i * IntPtr.Size));
            }

            InputEndpointApi.Api_FreeEndpointsInfo(endpointsInfo, endpointsCount);

            return sessionHandle;
        }

        private static void AddAndRemoveVirtualDevice(EndpointCallbacksCounter callbacksCounter)
        {
            var timeout = DevicesUtilities.EndpointsSearchTimeout;

            using (VirtualDevice.Create(Guid.NewGuid().ToString()))
            {
                ClassicAssert.IsTrue(
                    WaitOperations.Wait(() => callbacksCounter.AddedOperationsReceived, timeout),
                    $"Open session didn't receive endpoint added callbacks for {timeout} ({callbacksCounter}).");
            }

            ClassicAssert.IsTrue(
                WaitOperations.Wait(() => callbacksCounter.RemovedOperationsReceived, timeout),
                $"Open session didn't receive endpoint removed callbacks for {timeout} ({callbacksCounter}).");
        }

        private static void CheckClosedSessionsCallbacksNotInvoked(ICollection<EndpointCallbacksCounter> closedSessionsCallbacksCounters)
        {
            foreach (var callbacksCounter in closedSessionsCallbacksCounters)
            {
                ClassicAssert.AreEqual(
                    0,
                    callbacksCounter.TotalCount,
                    $"Endpoint callbacks of a closed session were invoked ({callbacksCounter}).");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference[] OpenAndCloseSessionWithAbandonedCallbacks(StrongBox<int> invocationsCount)
        {
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback = (_, _) => Interlocked.Increment(ref invocationsCount.Value);
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback = (_, _) => Interlocked.Increment(ref invocationsCount.Value);

            var sessionHandle = OpenSessionAndWaitForInitialEnumeration(inputEndpointCallback, outputEndpointCallback);
            sessionHandle.Dispose();

            ClassicAssert.IsTrue(sessionHandle.IsClosed, "Session handle is not closed after disposing.");

            return new[]
            {
                new WeakReference(inputEndpointCallback),
                new WeakReference(outputEndpointCallback),
            };
        }

        private static IntPtr CreateSessionHandle(
            MidiDevicesSessionApi.InputEndpointCallback inputEndpointCallback,
            MidiDevicesSessionApi.OutputEndpointCallback outputEndpointCallback,
            int waitAfterSessionCreatedMs)
        {
            var openSessionResult = MidiDevicesSessionApi.Api_OpenSession(
                Guid.NewGuid().ToString(),
                MidiConfiguration.GetConfigurationHandle(),
                inputEndpointCallback,
                outputEndpointCallback,
                out var sessionRawHandle,
                out _);

            ClassicAssert.AreEqual(
                MidiDevicesSessionApi.SESSION_OPENRESULT.SESSION_OPENRESULT_OK,
                openSessionResult,
                "Session was not opened successfully.");

            if (waitAfterSessionCreatedMs > 0)
                WaitOperations.Wait(waitAfterSessionCreatedMs);

            return sessionRawHandle;
        }

        private static void InputEndpointCallback(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
        {
        }

        private static void OutputEndpointCallback(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
        {
        }

        private static void NativeApiActivityCallback(IntPtr record)
        {
        }

        #endregion
    }
}
