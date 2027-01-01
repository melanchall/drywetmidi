using System;
using System.Runtime.InteropServices;
using System.Threading;
using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Common;

#if NET7_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace Melanchall.DryWetMidi.Multimedia
{
    internal static partial class MidiDevicesSessionApi
    {
        #region Nested enums

        public enum SESSION_CALLBACKOPERATION
        {
            SESSION_CALLBACKOPERATION_ENDPOINTADDED = 0,
            SESSION_CALLBACKOPERATION_ENDPOINTREMOVED = 1
        }

        public enum SESSION_OPENRESULT
        {
            SESSION_OPENRESULT_OK = 0,

            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            SESSION_OPENRESULT_CANTCREATEWMSSDKINITIALIZER = 1,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            SESSION_OPENRESULT_CANTINITIALIZEWMSSDK = 2,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            SESSION_OPENRESULT_OLDWMSSDK = 3,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            SESSION_OPENRESULT_WMSSERVICEUNAVAILABLE = 4,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            SESSION_OPENRESULT_WMSUNKNOWNERROR = 5,

            SESSION_OPENRESULT_SERVERSTARTERROR = 101,
            SESSION_OPENRESULT_WRONGTHREAD = 102,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            SESSION_OPENRESULT_NOTPERMITTED = 103,
            SESSION_OPENRESULT_UNKNOWNERROR = 104,
            SESSION_OPENRESULT_THREADSTARTERROR = 105,
            SESSION_OPENRESULT_CLIENTCREATIONTIMEOUT = 106,

            SESSION_OPENRESULT_FAILEDOPENSEQUENCER = 201,
            SESSION_OPENRESULT_FAILEDSETCLIENTNAME = 202,
            SESSION_OPENRESULT_FAILEDCREATEANNOUNCEPORT = 203,
            SESSION_OPENRESULT_FAILEDSUBSCRIBEANNOUNCE = 204,
            SESSION_OPENRESULT_FAILEDCREATEWAKEUPEVENT = 205,
            SESSION_OPENRESULT_FAILEDCREATEDECODER = 206,
            SESSION_OPENRESULT_FAILEDSTARTTHREAD = 207,
        }

        public enum SESSION_CLOSERESULT
        {
            SESSION_CLOSERESULT_OK = 0,
            SESSION_CLOSERESULT_THREADEXITTIMEOUT = 101,
        }

        [Flags]
        public enum SESSION_WORKERSTATE_MAC
        {
            SESSION_WORKERSTATE_MAC_STARTED = 1,
            SESSION_WORKERSTATE_MAC_RUNNING = 2,
            SESSION_WORKERSTATE_MAC_CLIENTCREATED = 4,
            SESSION_WORKERSTATE_MAC_RUNLOOPSTARTED = 8,
            SESSION_WORKERSTATE_MAC_EXITED = 16,
            SESSION_WORKERSTATE_MAC_SESSIONCLOSED = 32,
            SESSION_WORKERSTATE_MAC_RUNLOOPRETURNED = 64,
            SESSION_WORKERSTATE_MAC_RUNLOOPSOURCECREATED = 128,
        }

        #endregion

        #region Delegates

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void InputEndpointCallback(IntPtr info, SESSION_CALLBACKOPERATION operation);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void OutputEndpointCallback(IntPtr info, SESSION_CALLBACKOPERATION operation);

        #endregion

        #region Extern functions

#if NET7_0_OR_GREATER
        [LibraryImport(NativeApi.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial SESSION_OPENRESULT OpenSession_Win(
            string name,
            MidiConfigurationHandle configuration,
            InputEndpointCallback inputEndpointCallback,
            OutputEndpointCallback outputEndpointCallback,
            out IntPtr handle,
            out int errorCode);

        [LibraryImport(NativeApi.LibraryName, StringMarshalling = StringMarshalling.Utf8)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial SESSION_OPENRESULT OpenSession_Mac(string name, MidiConfigurationHandle configuration, InputEndpointCallback inputEndpointCallback, OutputEndpointCallback outputEndpointCallback, out IntPtr handle, out int errorCode);

        [LibraryImport(NativeApi.LibraryName, StringMarshalling = StringMarshalling.Utf8)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial SESSION_OPENRESULT OpenSession_Lin(
            string name,
            MidiConfigurationHandle configuration,
            InputEndpointCallback inputEndpointCallback,
            OutputEndpointCallback outputEndpointCallback,
            out IntPtr handle,
            out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial SESSION_CLOSERESULT CloseSession(IntPtr handle);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial void StopSession_Win(IntPtr handle);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial byte IsSessionReadyToClose_Win(IntPtr handle);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial uint IsSessionWorkerThreadRunning_Mac(IntPtr handle);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial SESSION_WORKERSTATE_MAC GetSessionWorkerDiagnostics_Mac(
            IntPtr handle,
            out int clientCreationStatus);

#else
        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        private static extern SESSION_OPENRESULT OpenSession_Win(
            string name,
            MidiConfigurationHandle configuration,
            InputEndpointCallback inputEndpointCallback,
            OutputEndpointCallback outputEndpointCallback,
            out IntPtr handle,
            out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private static extern SESSION_OPENRESULT OpenSession_Mac(string name, MidiConfigurationHandle configuration, InputEndpointCallback inputEndpointCallback, OutputEndpointCallback outputEndpointCallback, out IntPtr handle, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private static extern SESSION_OPENRESULT OpenSession_Lin(
            string name,
            MidiConfigurationHandle configuration,
            InputEndpointCallback inputEndpointCallback,
            OutputEndpointCallback outputEndpointCallback,
            out IntPtr handle,
            out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern SESSION_CLOSERESULT CloseSession(IntPtr handle);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern void StopSession_Win(IntPtr handle);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern byte IsSessionReadyToClose_Win(IntPtr handle);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern uint IsSessionWorkerThreadRunning_Mac(IntPtr handle);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern SESSION_WORKERSTATE_MAC GetSessionWorkerDiagnostics_Mac(
            IntPtr handle,
            out int clientCreationStatus);
#endif

        #endregion

        #region Methods

        public static SESSION_OPENRESULT Api_OpenSession(
            string name,
            MidiConfigurationHandle configuration,
            InputEndpointCallback inputEndpointCallback,
            OutputEndpointCallback outputEndpointCallback,
            out IntPtr handle,
            out int errorCode)
        {
            var handleLocal = IntPtr.Zero;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
            {
                switch (CommonApi.Api_GetOsType())
                {
                    case CommonApi.OsType.Windows:
                        return OpenSession_Win(
                            name,
                            configuration,
                            inputEndpointCallback,
                            outputEndpointCallback,
                            out handleLocal,
                            out errorCodeLocal);
                    case CommonApi.OsType.MacOS:
                        return OpenSession_Mac(
                            name,
                            configuration,
                            inputEndpointCallback,
                            outputEndpointCallback,
                            out handleLocal,
                            out errorCodeLocal);
                    case CommonApi.OsType.Linux:
                        return OpenSession_Lin(
                            name,
                            configuration,
                            inputEndpointCallback,
                            outputEndpointCallback,
                            out handleLocal,
                            out errorCodeLocal);
                }

                throw new NotImplementedException();
            });
            
            handle = handleLocal;
            errorCode = errorCodeLocal;
            
            return result;
        }

        public static SESSION_CLOSERESULT Api_CloseSession(IntPtr handle)
        {
            if (CommonApi.Api_GetOsType() == CommonApi.OsType.Windows)
            {
                // Endpoint callbacks can call native API via the MIDI operations executor, so in-flight
                // callbacks must be drained without occupying the executor's worker thread
                MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                    StopSession_Win(handle));

                while (!MidiOperationsExecutor.Instance.ExecuteOperation(() => IsSessionReadyToClose_Win(handle) != 0))
                {
                    Thread.Sleep(1);
                }
            }

            return MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                CloseSession(handle));
        }

        public static bool Api_IsSessionWorkerThreadRunning_Mac(IntPtr handle)
        {
            return MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                IsSessionWorkerThreadRunning_Mac(handle) != 0);
        }

        public static SESSION_WORKERSTATE_MAC Api_GetSessionWorkerDiagnostics_Mac(
            IntPtr handle,
            out int clientCreationStatus)
        {
            var clientCreationStatusLocal = 0;

            var workerState = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                GetSessionWorkerDiagnostics_Mac(handle, out clientCreationStatusLocal));

            clientCreationStatus = clientCreationStatusLocal;

            return workerState;
        }

        #endregion
    }
}
