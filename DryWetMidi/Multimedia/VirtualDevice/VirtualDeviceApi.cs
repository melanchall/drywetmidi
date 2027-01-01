using System;
using System.Runtime.InteropServices;
using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Common;

#if NET7_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace Melanchall.DryWetMidi.Multimedia
{
    internal static partial class VirtualDeviceApi
    {
        #region Nested enums

        public enum VIRTUAL_OPENRESULT
        {
            VIRTUAL_OPENRESULT_OK = 0,

            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_WMSUNAVAILABLE = 1,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_WMSBASICLOOPBACKUNAVAILABLE = 2,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_FAILED = 3,
            VIRTUAL_OPENRESULT_FAILEDGETINPUTDEVICEINFO = 4,
            VIRTUAL_OPENRESULT_FAILEDGETOUTPUTDEVICEINFO = 5,

            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_WMSERROR = 6,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_CLIENTAPIEXCEPTION = 7,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_INVALIDUNIQUEID = 8,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_DUPLICATEENDPOINTNAME = 9,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_DUPLICATEUNIQUEID = 10,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_ENDPOINTCREATIONFAILED = 11,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_ENDPOINTNOTFOUND = 12,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_INVALIDARGUMENT = 13,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_INVALIDJSON = 14,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_INVALIDORMISSINGASSOCIATIONID = 15,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_INVALIDORMISSINGENDPOINTNAME = 16,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.WmsError)]
            VIRTUAL_OPENRESULT_UNRECOGNIZEDCOMMAND = 17,

            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            VIRTUAL_OPENRESULT_CREATESOURCE_NOTPERMITTED = 101,
            VIRTUAL_OPENRESULT_CREATESOURCE_SERVERSTARTERROR = 102,
            VIRTUAL_OPENRESULT_CREATESOURCE_WRONGTHREAD = 103,
            VIRTUAL_OPENRESULT_CREATESOURCE_UNKNOWNERROR = 104,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            VIRTUAL_OPENRESULT_CREATEDESTINATION_NOTPERMITTED = 105,
            VIRTUAL_OPENRESULT_CREATEDESTINATION_SERVERSTARTERROR = 106,
            VIRTUAL_OPENRESULT_CREATEDESTINATION_WRONGTHREAD = 107,
            VIRTUAL_OPENRESULT_CREATEDESTINATION_UNKNOWNERROR = 108,
            VIRTUAL_OPENRESULT_CREATESOURCE_FAILEDPROCESSNAME = 109,
            VIRTUAL_OPENRESULT_CREATEDESTINATION_FAILEDPROCESSNAME = 110,

            VIRTUAL_OPENRESULT_FAILEDCREATEPORT = 201
        }

        public enum VIRTUAL_CLOSERESULT
        {
            VIRTUAL_CLOSERESULT_OK = 0,

            VIRTUAL_CLOSERESULT_FAILED = 1,
            VIRTUAL_CLOSERESULT_WMSERROR = 2,

            VIRTUAL_CLOSERESULT_DISPOSESOURCE_UNKNOWNENDPOINT = 101,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            VIRTUAL_CLOSERESULT_DISPOSESOURCE_NOTPERMITTED = 102,
            VIRTUAL_CLOSERESULT_DISPOSESOURCE_UNKNOWNERROR = 103,
            VIRTUAL_CLOSERESULT_DISPOSEDESTINATION_UNKNOWNENDPOINT = 104,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            VIRTUAL_CLOSERESULT_DISPOSEDESTINATION_NOTPERMITTED = 105,
            VIRTUAL_CLOSERESULT_DISPOSEDESTINATION_UNKNOWNERROR = 106,

            VIRTUAL_CLOSERESULT_FAILEDDELETEPORT = 201
        }

        public enum VIRTUAL_SENDBACKRESULT
        {
            VIRTUAL_SENDBACKRESULT_OK = 0,
            VIRTUAL_SENDBACKRESULT_UNKNOWNERROR_TE = 1,

            VIRTUAL_SENDBACKRESULT_UNKNOWNENDPOINT = 101,
            VIRTUAL_SENDBACKRESULT_WRONGENDPOINT = 102,
            [NativeApi.NativeErrorType(NativeApi.NativeErrorType.NotPermitted)]
            VIRTUAL_SENDBACKRESULT_NOTPERMITTED = 103,
            VIRTUAL_SENDBACKRESULT_SERVERSTARTERROR = 104,
            VIRTUAL_SENDBACKRESULT_WRONGTHREAD = 105,
            VIRTUAL_SENDBACKRESULT_UNKNOWNERROR = 106,
            VIRTUAL_SENDBACKRESULT_MESSAGESENDERROR = 107
        }

        public enum VIRTUAL_MUTERESULT
        {
            VIRTUAL_MUTERESULT_OK = 0,

            VIRTUAL_MUTERESULT_FAILED = 1,
            VIRTUAL_MUTERESULT_WMSERROR = 2,
        }

        public enum VIRTUAL_UNMUTERESULT
        {
            VIRTUAL_UNMUTERESULT_OK = 0,

            VIRTUAL_UNMUTERESULT_FAILED = 1,
            VIRTUAL_UNMUTERESULT_WMSERROR = 2,
        }

        #endregion

        #region Delegates

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void Callback_Mac(IntPtr pktlist, IntPtr readProcRefCon, IntPtr srcConnRefCon);

        #endregion

        #region Extern functions

#if NET7_0_OR_GREATER
        [LibraryImport(NativeApi.LibraryName, StringMarshalling = StringMarshalling.Utf8)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial VIRTUAL_OPENRESULT OpenVirtualDevice_Mac(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, Callback_Mac callback, out IntPtr info, out int errorCode);

        [LibraryImport(NativeApi.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial VIRTUAL_OPENRESULT OpenVirtualDevice_Win(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr info, out int errorCode);

        [LibraryImport(NativeApi.LibraryName, StringMarshalling = StringMarshalling.Utf8)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial VIRTUAL_OPENRESULT OpenVirtualDevice_Lin(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr info, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial VIRTUAL_CLOSERESULT CloseVirtualDevice(IntPtr info, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial void AbandonVirtualDevice_Win(IntPtr info);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial VIRTUAL_SENDBACKRESULT SendDataBackFromVirtualDevice(IntPtr pktlist, IntPtr readProcRefCon, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial IntPtr GetInputEndpointInfoFromVirtualDevice(IntPtr info);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial IntPtr GetOutputEndpointInfoFromVirtualDevice(IntPtr info);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial VIRTUAL_MUTERESULT MuteVirtualDevice(VirtualDeviceHandle info, MidiConfigurationHandle configuration);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial VIRTUAL_UNMUTERESULT UnmuteVirtualDevice(VirtualDeviceHandle info, MidiConfigurationHandle configuration);
#else
        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private static extern VIRTUAL_OPENRESULT OpenVirtualDevice_Mac(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, Callback_Mac callback, out IntPtr info, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        private static extern VIRTUAL_OPENRESULT OpenVirtualDevice_Win(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr info, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private static extern VIRTUAL_OPENRESULT OpenVirtualDevice_Lin(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr info, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern VIRTUAL_CLOSERESULT CloseVirtualDevice(IntPtr info, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern void AbandonVirtualDevice_Win(IntPtr info);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern VIRTUAL_SENDBACKRESULT SendDataBackFromVirtualDevice(IntPtr pktlist, IntPtr readProcRefCon, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr GetInputEndpointInfoFromVirtualDevice(IntPtr info);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr GetOutputEndpointInfoFromVirtualDevice(IntPtr info);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern VIRTUAL_MUTERESULT MuteVirtualDevice(VirtualDeviceHandle info, MidiConfigurationHandle configuration);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern VIRTUAL_UNMUTERESULT UnmuteVirtualDevice(VirtualDeviceHandle info, MidiConfigurationHandle configuration);
#endif

        #endregion

        #region Methods

        public static VIRTUAL_OPENRESULT Api_OpenDevice_Mac(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, Callback_Mac callback, out IntPtr info, out int errorCode)
        {
            var infoLocal = IntPtr.Zero;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                OpenVirtualDevice_Mac(name, configuration, sessionHandle, callback, out infoLocal, out errorCodeLocal));
            
            info = infoLocal;
            errorCode = errorCodeLocal;
            
            return result;
        }

        public static VIRTUAL_OPENRESULT Api_OpenDevice_Win(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr info, out int errorCode)
        {
            var infoLocal = IntPtr.Zero;
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                OpenVirtualDevice_Win(name, configuration, sessionHandle, out infoLocal, out errorCodeLocal));
            
            info = infoLocal;
            errorCode = errorCodeLocal;
            
            return result;
        }

        public static VIRTUAL_OPENRESULT Api_OpenDevice_Lin(string name, MidiConfigurationHandle configuration, MidiDevicesSessionHandle sessionHandle, out IntPtr info, out int errorCode)
        {
            var infoLocal = IntPtr.Zero;
            var errorCodeLocal = 0;

            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                OpenVirtualDevice_Lin(name, configuration, sessionHandle, out infoLocal, out errorCodeLocal));

            info = infoLocal;
            errorCode = errorCodeLocal;

            return result;
        }

        public static VIRTUAL_CLOSERESULT Api_CloseDevice(IntPtr info, out int errorCode)
        {
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                CloseVirtualDevice(info, out errorCodeLocal));
            
            errorCode = errorCodeLocal;
            return result;
        }

        public static void Api_AbandonDevice_Win(IntPtr info)
        {
            MidiOperationsExecutor.Instance.ExecuteOperation(() => AbandonVirtualDevice_Win(info));
        }

        public static VIRTUAL_SENDBACKRESULT Api_SendDataBack(IntPtr pktlist, IntPtr readProcRefCon, out int errorCode)
        {
            var errorCodeLocal = 0;
            
            var result = MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                SendDataBackFromVirtualDevice(pktlist, readProcRefCon, out errorCodeLocal));
            
            errorCode = errorCodeLocal;
            return result;
        }

        public static IntPtr Api_GetInputEndpointInfo(IntPtr info)
        {
            return MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                GetInputEndpointInfoFromVirtualDevice(info));
        }

        public static IntPtr Api_GetOutputEndpointInfo(IntPtr info)
        {
            return MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                GetOutputEndpointInfoFromVirtualDevice(info));
        }

        public static VIRTUAL_MUTERESULT Api_MuteDevice(VirtualDeviceHandle info, MidiConfigurationHandle configuration)
        {
            return MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                MuteVirtualDevice(info, configuration));
        }

        public static VIRTUAL_UNMUTERESULT Api_UnmuteDevice(VirtualDeviceHandle info, MidiConfigurationHandle configuration)
        {
            return MidiOperationsExecutor.Instance.ExecuteOperation(() =>
                UnmuteVirtualDevice(info, configuration));
        }

        #endregion
    }
}
