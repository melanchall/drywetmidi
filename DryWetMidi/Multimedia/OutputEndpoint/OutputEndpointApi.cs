using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Configuration;
using System;
using System.Runtime.InteropServices;

#if NET7_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace Melanchall.DryWetMidi.Multimedia
{
    internal static partial class OutputEndpointApi
    {
        #region Nested enums

        public enum OUT_GETALLINFORESULT
        {
            OUT_GETALLINFORESULT_OK = 0,

            OUT_GETALLINFORESULT_BADDEVICEID = 1,
            OUT_GETALLINFORESULT_INVALIDSTRUCTURE = 2,
            OUT_GETALLINFORESULT_NODRIVER = 3,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NoMemory)]
            OUT_GETALLINFORESULT_NOMEMORY = 4,
            OUT_GETALLINFORESULT_UNKNOWNWMSERROR = 5,

            OUT_GETALLINFORESULT_ENDPOINTNOTFOUND = 101,

            OUT_GETALLINFORESULT_FAILEDQUERYSEQUENCER = 201,

            OUT_GETALLINFORESULT_UNKNOWNERROR = 1000,
            OUT_GETALLINFORESULT_UNKNOWNERRORONGETINFO = 1001
        }

        public enum OUT_OPENRESULT
        {
            OUT_OPENRESULT_OK = 0,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.InUse)]
            OUT_OPENRESULT_ALLOCATED = 1,
            OUT_OPENRESULT_BADDEVICEID = 2,
            OUT_OPENRESULT_INVALIDFLAG = 3,
            OUT_OPENRESULT_INVALIDSTRUCTURE = 4,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NoMemory)]
            OUT_OPENRESULT_NOMEMORY = 5,

            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            OUT_OPENRESULT_GETCONNECTION_OPENFAILED = 6,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            OUT_OPENRESULT_GETCONNECTION_UNKNOWNERROR = 7,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            OUT_OPENRESULT_UNKNOWNWMSERROR = 8,

            OUT_OPENRESULT_INVALIDCLIENT = 101,
            OUT_OPENRESULT_INVALIDPORT = 102,
            OUT_OPENRESULT_WRONGTHREAD = 103,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            OUT_OPENRESULT_NOTPERMITTED = 104,
            OUT_OPENRESULT_UNKNOWNERROR = 105,

            OUT_OPENRESULT_FAILEDCREATEPORT = 201,
            OUT_OPENRESULT_FAILEDSUBSCRIBE = 202,
            OUT_OPENRESULT_FAILEDCREATEENCODER = 203
        }

        public enum OUT_CLOSERESULT
        {
            OUT_CLOSERESULT_OK = 0,
            OUT_CLOSERESULT_RESET_INVALIDHANDLE = 1,
            OUT_CLOSERESULT_RESET_UNKNOWNERROR = 1000,
            OUT_CLOSERESULT_CLOSE_STILLPLAYING = 2,
            OUT_CLOSERESULT_CLOSE_INVALIDHANDLE = 3,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NoMemory)]
            OUT_CLOSERESULT_CLOSE_NOMEMORY = 4,
            OUT_CLOSERESULT_CLOSE_UNKNOWNERROR = 2000,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            OUT_CLOSERESULT_UNKNOWNWMSERROR = 5,

            OUT_CLOSERESULT_FAILEDDELETEPORT = 201,
        }

        public enum OUT_SENDSHORTRESULT
        {
            OUT_SENDSHORTRESULT_OK = 0,
            OUT_SENDSHORTRESULT_BADOPENMODE = 1,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.Busy)]
            OUT_SENDSHORTRESULT_NOTREADY = 2,
            OUT_SENDSHORTRESULT_INVALIDHANDLE = 3,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            OUT_SENDSHORTRESULT_SENDERROR = 4,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            OUT_SENDSHORTRESULT_UNKNOWNWMSERROR = 5,

            OUT_SENDSHORTRESULT_INVALIDCLIENT = 101,
            OUT_SENDSHORTRESULT_INVALIDPORT = 102,
            OUT_SENDSHORTRESULT_WRONGENDPOINT = 103,
            OUT_SENDSHORTRESULT_UNKNOWNENDPOINT = 104,
            OUT_SENDSHORTRESULT_COMMUNICATIONERROR = 105,
            OUT_SENDSHORTRESULT_SERVERSTARTERROR = 106,
            OUT_SENDSHORTRESULT_WRONGTHREAD = 107,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            OUT_SENDSHORTRESULT_NOTPERMITTED = 108,
            OUT_SENDSHORTRESULT_UNKNOWNERROR = 109,
            OUT_SENDSHORTRESULT_PACKETLISTADDFAILED = 110,

            OUT_SENDSHORTRESULT_FAILEDENCODE = 201,
            OUT_SENDSHORTRESULT_FAILEDSEND = 202
        }

        public enum OUT_SENDSYSEXRESULT
        {
            OUT_SENDSYSEXRESULT_OK = 0,
            OUT_SENDSYSEXRESULT_PREPAREBUFFER_INVALIDHANDLE = 1,
            OUT_SENDSYSEXRESULT_PREPAREBUFFER_INVALIDADDRESS = 2,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NoMemory)]
            OUT_SENDSYSEXRESULT_PREPAREBUFFER_NOMEMORY = 3,
            OUT_SENDSYSEXRESULT_PREPAREBUFFER_UNKNOWNERROR = 1000,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.Busy)]
            OUT_SENDSYSEXRESULT_NOTREADY = 4,
            OUT_SENDSYSEXRESULT_UNPREPARED = 5,
            OUT_SENDSYSEXRESULT_INVALIDHANDLE = 6,
            OUT_SENDSYSEXRESULT_INVALIDSTRUCTURE = 7,
            OUT_SENDSYSEXRESULT_SENDERROR = 8,
            OUT_SENDSYSEXRESULT_UNKNOWNWMSERROR = 9,

            OUT_SENDSYSEXRESULT_INVALIDCLIENT = 101,
            OUT_SENDSYSEXRESULT_INVALIDPORT = 102,
            OUT_SENDSYSEXRESULT_WRONGENDPOINT = 103,
            OUT_SENDSYSEXRESULT_UNKNOWNENDPOINT = 104,
            OUT_SENDSYSEXRESULT_COMMUNICATIONERROR = 105,
            OUT_SENDSYSEXRESULT_SERVERSTARTERROR = 106,
            OUT_SENDSYSEXRESULT_WRONGTHREAD = 107,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            OUT_SENDSYSEXRESULT_NOTPERMITTED = 108,
            OUT_SENDSYSEXRESULT_UNKNOWNERROR = 109,
            OUT_SENDSYSEXRESULT_INVALIDDATA = 110,
            OUT_SENDSYSEXRESULT_DATATOOLARGE = 111,
            OUT_SENDSYSEXRESULT_PACKETLISTADDFAILED = 112,

            OUT_SENDSYSEXRESULT_INVALIDSYSEXDATA = 201,
            OUT_SENDSYSEXRESULT_FAILEDSEND = 202
        }

        public enum OUT_GETSYSEXDATARESULT
        {
            OUT_GETSYSEXDATARESULT_OK = 0,
            OUT_GETSYSEXDATARESULT_STILLPLAYING = 1,
            OUT_GETSYSEXDATARESULT_INVALIDSTRUCTURE = 2,
            OUT_GETSYSEXDATARESULT_INVALIDHANDLE = 3,
            OUT_GETSYSEXDATARESULT_UNKNOWNERROR = 1000
        }

        public enum OUT_GETPROPERTYRESULT
        {
            OUT_GETPROPERTYRESULT_OK = 0,

            OUT_GETPROPERTYRESULT_PROPERTYUNAVAILABLE = 101,
            OUT_GETPROPERTYRESULT_FAILEDGETVALUE = 102,
            OUT_GETPROPERTYRESULT_FAILEDFILLVALUEBUFFER = 103,
        }

        #endregion

        #region Delegates

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void Callback_Win(IntPtr hMidi, NativeApi.MidiMessage wMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);

        #endregion

        #region Extern functions

#if NET7_0_OR_GREATER
        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETALLINFORESULT GetOutputEndpointsInfo_Win(MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, [MarshalAs(UnmanagedType.U1)] bool forceWinMM, out IntPtr devicesInfo, out int devicesCount, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETALLINFORESULT GetOutputEndpointsInfo_Mac(MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr devicesInfo, out int devicesCount, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETALLINFORESULT GetOutputEndpointsInfo_Lin(MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr devicesInfo, out int devicesCount, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial void FreeOutputEndpointsInfo(IntPtr array, int size);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETPROPERTYRESULT GetOutputEndpointName(IntPtr info, out IntPtr value, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETPROPERTYRESULT GetOutputEndpointId_Win(IntPtr info, out IntPtr value, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETPROPERTYRESULT GetOutputEndpointId_Mac(IntPtr info, out int value, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETPROPERTYRESULT GetOutputEndpointId_Lin(IntPtr info, out IntPtr value, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_OPENRESULT OpenOutputEndpoint_Win(IntPtr info, MidiDevicesSessionHandle sessionHandle, Callback_Win callback, out IntPtr handle, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_OPENRESULT OpenOutputEndpoint_Mac(IntPtr info, MidiDevicesSessionHandle sessionHandle, out IntPtr handle, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_OPENRESULT OpenOutputEndpoint_Lin(IntPtr info, MidiDevicesSessionHandle sessionHandle, out IntPtr handle, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_CLOSERESULT CloseOutputEndpoint(IntPtr handle, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_SENDSHORTRESULT SendShortEventToOutputEndpoint(IntPtr handle, MidiDevicesSessionHandle sessionHandle, int message, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_SENDSYSEXRESULT SendSysExEventToOutputEndpoint_Mac(IntPtr handle, byte[] data, uint dataSize, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_SENDSYSEXRESULT SendSysExEventToOutputEndpoint_Lin(IntPtr handle, byte[] data, uint dataSize, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_SENDSYSEXRESULT SendSysExEventToOutputEndpoint_Win(IntPtr handle, MidiDevicesSessionHandle sessionHandle, IntPtr data, int size, out int dataTransferred, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OUT_GETSYSEXDATARESULT GetOutputEndpointSysExBufferData(IntPtr handle, IntPtr header, out IntPtr data, out int size, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial void DeleteOutputEndpointInfo(IntPtr info);
#else
        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETALLINFORESULT GetOutputEndpointsInfo_Win(MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, [MarshalAs(UnmanagedType.U1)] bool forceWinMM, out IntPtr devicesInfo, out int devicesCount, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETALLINFORESULT GetOutputEndpointsInfo_Mac(MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr devicesInfo, out int devicesCount, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETALLINFORESULT GetOutputEndpointsInfo_Lin(MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr devicesInfo, out int devicesCount, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FreeOutputEndpointsInfo(IntPtr array, int size);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETPROPERTYRESULT GetOutputEndpointName(IntPtr info, out IntPtr value, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETPROPERTYRESULT GetOutputEndpointId_Win(IntPtr info, out IntPtr value, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETPROPERTYRESULT GetOutputEndpointId_Mac(IntPtr info, out int value, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETPROPERTYRESULT GetOutputEndpointId_Lin(IntPtr info, out IntPtr value, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_OPENRESULT OpenOutputEndpoint_Win(IntPtr info, MidiDevicesSessionHandle sessionHandle, Callback_Win callback, out IntPtr handle, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_OPENRESULT OpenOutputEndpoint_Mac(IntPtr info, MidiDevicesSessionHandle sessionHandle, out IntPtr handle, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_OPENRESULT OpenOutputEndpoint_Lin(IntPtr info, MidiDevicesSessionHandle sessionHandle, out IntPtr handle, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_CLOSERESULT CloseOutputEndpoint(IntPtr handle, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_SENDSHORTRESULT SendShortEventToOutputEndpoint(IntPtr handle, MidiDevicesSessionHandle sessionHandle, int message, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_SENDSYSEXRESULT SendSysExEventToOutputEndpoint_Mac(IntPtr handle, byte[] data, uint dataSize, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_SENDSYSEXRESULT SendSysExEventToOutputEndpoint_Lin(IntPtr handle, byte[] data, uint dataSize, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_SENDSYSEXRESULT SendSysExEventToOutputEndpoint_Win(IntPtr handle, MidiDevicesSessionHandle sessionHandle, IntPtr data, int size, out int dataTransferred, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OUT_GETSYSEXDATARESULT GetOutputEndpointSysExBufferData(IntPtr handle, IntPtr header, out IntPtr data, out int size, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern void DeleteOutputEndpointInfo(IntPtr info);
#endif

        #endregion

        #region Methods

        public static OUT_GETALLINFORESULT Api_GetEndpointsInfo(MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, bool forceWinMM, out IntPtr devicesInfo, out int devicesCount, out int errorCode)
        {
            var devicesInfoLocal = IntPtr.Zero;
            var devicesCountLocal = 0;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
            {
                var osType = CommonApi.Api_GetOsType();
                switch (osType)
                {
                    case CommonApi.OsType.Windows:
                        return GetOutputEndpointsInfo_Win(configuration, sessionHandle, forceWinMM, out devicesInfoLocal, out devicesCountLocal, out errorCodeLocal);
                    case CommonApi.OsType.MacOS:
                        return GetOutputEndpointsInfo_Mac(configuration, sessionHandle, out devicesInfoLocal, out devicesCountLocal, out errorCodeLocal);
                    case CommonApi.OsType.Linux:
                        return GetOutputEndpointsInfo_Lin(configuration, sessionHandle, out devicesInfoLocal, out devicesCountLocal, out errorCodeLocal);
                }

                throw new NotImplementedException($"Getting output endpoints info is not implemented for {osType}.");
            });
            
            devicesInfo = devicesInfoLocal;
            devicesCount = devicesCountLocal;
            errorCode = errorCodeLocal;
            
            return result;
        }

        public static void Api_FreeEndpointsInfo(IntPtr array, int size)
        {
            FreeOutputEndpointsInfo(array, size);
        }

        public static OUT_OPENRESULT Api_OpenEndpoint_Win(IntPtr info, MidiDevicesSessionHandle sessionHandle, Callback_Win callback, out IntPtr handle, out int errorCode)
        {
            var handleLocal = IntPtr.Zero;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                OpenOutputEndpoint_Win(info, sessionHandle, callback, out handleLocal, out errorCodeLocal));
            
            handle = handleLocal;
            errorCode = errorCodeLocal;
            
            return result;
        }

        public static OUT_OPENRESULT Api_OpenEndpoint_Mac(IntPtr info, MidiDevicesSessionHandle sessionHandle, out IntPtr handle, out int errorCode)
        {
            var handleLocal = IntPtr.Zero;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                OpenOutputEndpoint_Mac(info, sessionHandle, out handleLocal, out errorCodeLocal));
            
            handle = handleLocal;
            errorCode = errorCodeLocal;
            
            return result;
        }

        public static OUT_OPENRESULT Api_OpenEndpoint_Lin(IntPtr info, MidiDevicesSessionHandle sessionHandle, out IntPtr handle, out int errorCode)
        {
            var handleLocal = IntPtr.Zero;
            var errorCodeLocal = 0;

            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                OpenOutputEndpoint_Lin(info, sessionHandle, out handleLocal, out errorCodeLocal));

            handle = handleLocal;
            errorCode = errorCodeLocal;

            return result;
        }

        public static OUT_CLOSERESULT Api_CloseEndpoint(IntPtr handle, out int errorCode)
        {
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                CloseOutputEndpoint(handle, out errorCodeLocal));
            
            errorCode = errorCodeLocal;
            return result;
        }

        public static OUT_SENDSHORTRESULT Api_SendShortEvent(IntPtr handle, MidiDevicesSessionHandle sessionHandle, int message, out int errorCode)
        {
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                SendShortEventToOutputEndpoint(handle, sessionHandle, message, out errorCodeLocal));
            
            errorCode = errorCodeLocal;
            return result;
        }

        public static OUT_SENDSYSEXRESULT Api_SendSysExEvent_Mac(IntPtr handle, byte[] data, uint dataSize, out int errorCode)
        {
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                SendSysExEventToOutputEndpoint_Mac(handle, data, dataSize, out errorCodeLocal));
            
            errorCode = errorCodeLocal;
            return result;
        }

        public static OUT_SENDSYSEXRESULT Api_SendSysExEvent_Lin(IntPtr handle, byte[] data, uint dataSize, out int errorCode)
        {
            var errorCodeLocal = 0;

            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                SendSysExEventToOutputEndpoint_Lin(handle, data, dataSize, out errorCodeLocal));

            errorCode = errorCodeLocal;
            return result;
        }

        public static OUT_SENDSYSEXRESULT Api_SendSysExEvent_Win(IntPtr handle, MidiDevicesSessionHandle sessionHandle, IntPtr data, int size, out int dataTransferred, out int errorCode)
        {
            var dataTransferredLocal = 0;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                SendSysExEventToOutputEndpoint_Win(handle, sessionHandle, data, size, out dataTransferredLocal, out errorCodeLocal));
            
            dataTransferred = dataTransferredLocal;
            errorCode = errorCodeLocal;
            return result;
        }

        public static OUT_GETSYSEXDATARESULT Api_GetSysExBufferData(IntPtr handle, IntPtr header, out IntPtr data, out int size, out int errorCode)
        {
            var dataLocal = IntPtr.Zero;
            var sizeLocal = 0;
            var errorCodeLocal = 0;
            
            var result = GetOutputEndpointSysExBufferData(handle, header, out dataLocal, out sizeLocal, out errorCodeLocal);
            
            data = dataLocal;
            size = sizeLocal;
            errorCode = errorCodeLocal;
            
            return result;
        }

        public static OUT_GETPROPERTYRESULT Api_GetEndpointName(IntPtr info, out string name, out int errorCode)
        {
            name = string.Empty;

            var namePointer = IntPtr.Zero;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                GetOutputEndpointName(info, out namePointer, out errorCodeLocal));
            
            errorCode = errorCodeLocal;
            
            if (result != OUT_GETPROPERTYRESULT.OUT_GETPROPERTYRESULT_OK)
                return result;

            name = NativeApi.GetStringFromPointer(namePointer);
            NativeApi.FreeStringPointer(namePointer);

            return result;
        }

        public static OUT_GETPROPERTYRESULT Api_GetEndpointId(IntPtr info, out string id, out int errorCode)
        {
            errorCode = 0;
            id = string.Empty;

            OUT_GETPROPERTYRESULT result = default;

            var osType = CommonApi.Api_GetOsType();
            var errorCodeLocal = 0;

            if (osType == CommonApi.OsType.Windows)
            {
                var idPointer = IntPtr.Zero;
                
                result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                    GetOutputEndpointId_Win(info, out idPointer, out errorCodeLocal));
                
                errorCode = errorCodeLocal;
                
                if (result == OUT_GETPROPERTYRESULT.OUT_GETPROPERTYRESULT_OK)
                    id = NativeApi.GetStringFromPointer(idPointer);
            }
            else if (osType == CommonApi.OsType.MacOS)
            {
                var idValue = 0;
                
                result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                    GetOutputEndpointId_Mac(info, out idValue, out errorCodeLocal));
                
                errorCode = errorCodeLocal;
                
                if (result == OUT_GETPROPERTYRESULT.OUT_GETPROPERTYRESULT_OK)
                    id = idValue.ToString();
            }
            else if (osType == CommonApi.OsType.Linux)
            {
                var idPointer = IntPtr.Zero;

                result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                    GetOutputEndpointId_Lin(info, out idPointer, out errorCodeLocal));

                errorCode = errorCodeLocal;

                if (result == OUT_GETPROPERTYRESULT.OUT_GETPROPERTYRESULT_OK)
                    id = NativeApi.GetStringFromPointer(idPointer);
            }
            else
            {
                throw new NotImplementedException($"Getting output endpoints info is not implemented for {osType}.");
            }

            return result;
        }

        public static void Api_DeleteEndpointInfo(IntPtr info)
        {
            DeleteOutputEndpointInfo(info);
        }

        #endregion
    }
}
