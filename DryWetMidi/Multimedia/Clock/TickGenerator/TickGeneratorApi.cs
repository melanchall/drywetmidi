using System;
using System.Runtime.InteropServices;
using Melanchall.DryWetMidi.Common;

#if NET7_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace Melanchall.DryWetMidi.Multimedia
{
    internal static partial class TickGeneratorApi
    {
        #region Nested enums

        public enum TG_STARTRESULT
        {
            TG_STARTRESULT_OK = 0,

            TG_STARTRESULT_CANTGETDEVICECAPABILITIES = 1,
            TG_STARTRESULT_CANTSETTIMERCALLBACK = 2,

            TG_STARTRESULT_NORESOURCES = 101,
            TG_STARTRESULT_BADTHREADATTRIBUTE = 102,
            TG_STARTRESULT_UNKNOWNERROR = 199,

            TG_STARTRESULT_FAILEDCREATETIMER = 201,
            TG_STARTRESULT_FAILEDSETTIMER = 202,
            TG_STARTRESULT_FAILEDREGISTERTIMER = 203,
            TG_STARTRESULT_SESSIONCLOSED = 204
        }

        public enum TG_STOPRESULT
        {
            TG_STOPRESULT_OK = 0,

            TG_STOPRESULT_CANTENDPERIOD = 1,
            TG_STOPRESULT_CANTKILLEVENT = 2
        }

        #endregion

        #region Delegates

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void TimerCallback_Win(uint uID, uint uMsg, uint dwUser, uint dw1, uint dw2);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void TimerCallback_Mac();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void TimerCallbackWithContext_Mac(IntPtr context);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void ReleaseTimerCallbackContext_Mac(IntPtr context);

        private delegate TG_STARTRESULT StartTickGeneratorWithContext(
            int interval,
            IntPtr sessionHandle,
            TimerCallbackWithContext_Mac callback,
            ReleaseTimerCallbackContext_Mac releaseCallback,
            IntPtr callbackContext,
            out IntPtr info,
            out int errorCode);

        #endregion

        #region Fields

        private static readonly TimerCallbackWithContext_Mac CallbackWithContextMac = InvokeTimerCallbackMac;
        private static readonly ReleaseTimerCallbackContext_Mac ReleaseCallbackContextMac = ReleaseTimerCallbackContextMac;

        #endregion

        #region Extern functions

#if NET7_0_OR_GREATER
        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial TG_STARTRESULT StartHighPrecisionTickGenerator_Win(int interval, IntPtr sessionHandle, TimerCallback_Win callback, out IntPtr info, out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial TG_STARTRESULT StartHighPrecisionTickGenerator_Mac(
            int interval,
            IntPtr sessionHandle,
            TimerCallbackWithContext_Mac callback,
            ReleaseTimerCallbackContext_Mac releaseCallback,
            IntPtr callbackContext,
            out IntPtr info,
            out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial TG_STARTRESULT StartHighPrecisionTickGenerator_Lin(
            int interval,
            IntPtr sessionHandle,
            TimerCallbackWithContext_Mac callback,
            ReleaseTimerCallbackContext_Mac releaseCallback,
            IntPtr callbackContext,
            out IntPtr info,
            out int errorCode);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial TG_STOPRESULT StopHighPrecisionTickGenerator(IntPtr sessionHandle, IntPtr info, out int errorCode);
#else
        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        public static extern TG_STARTRESULT StartHighPrecisionTickGenerator_Win(int interval, IntPtr sessionHandle, TimerCallback_Win callback, out IntPtr info, out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern TG_STARTRESULT StartHighPrecisionTickGenerator_Mac(
            int interval,
            IntPtr sessionHandle,
            TimerCallbackWithContext_Mac callback,
            ReleaseTimerCallbackContext_Mac releaseCallback,
            IntPtr callbackContext,
            out IntPtr info,
            out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern TG_STARTRESULT StartHighPrecisionTickGenerator_Lin(
            int interval,
            IntPtr sessionHandle,
            TimerCallbackWithContext_Mac callback,
            ReleaseTimerCallbackContext_Mac releaseCallback,
            IntPtr callbackContext,
            out IntPtr info,
            out int errorCode);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        public static extern TG_STOPRESULT StopHighPrecisionTickGenerator(IntPtr sessionHandle, IntPtr info, out int errorCode);
#endif

        #endregion

        #region Methods

        public static TG_STARTRESULT Api_StartHighPrecisionTickGenerator_Win(int interval, IntPtr sessionHandle, TimerCallback_Win callback, out IntPtr info, out int errorCode)
        {
            return StartHighPrecisionTickGenerator_Win(interval, sessionHandle, callback, out info, out errorCode);
        }

        public static TG_STARTRESULT Api_StartHighPrecisionTickGenerator_Mac(int interval, IntPtr sessionHandle, TimerCallback_Mac callback, out IntPtr info, out int errorCode)
        {
            return StartHighPrecisionTickGeneratorWithContext(
                StartHighPrecisionTickGenerator_Mac,
                interval,
                sessionHandle,
                callback,
                out info,
                out errorCode);
        }

        public static TG_STARTRESULT Api_StartHighPrecisionTickGenerator_Lin(int interval, IntPtr sessionHandle, TimerCallback_Mac callback, out IntPtr info, out int errorCode)
        {
            return StartHighPrecisionTickGeneratorWithContext(
                StartHighPrecisionTickGenerator_Lin,
                interval,
                sessionHandle,
                callback,
                out info,
                out errorCode);
        }

        public static TG_STOPRESULT Api_StopHighPrecisionTickGenerator(IntPtr sessionHandle, IntPtr info, out int errorCode)
        {
            return StopHighPrecisionTickGenerator(sessionHandle, info, out errorCode);
        }

        private static TG_STARTRESULT StartHighPrecisionTickGeneratorWithContext(
            StartTickGeneratorWithContext startTickGenerator,
            int interval,
            IntPtr sessionHandle,
            TimerCallback_Mac callback,
            out IntPtr info,
            out int errorCode)
        {
            // The weak handle keeps the native context valid without preventing generator finalization.
            var callbackHandle = GCHandle.Alloc(callback, GCHandleType.Weak);

            try
            {
                var result = startTickGenerator(
                    interval,
                    sessionHandle,
                    CallbackWithContextMac,
                    ReleaseCallbackContextMac,
                    GCHandle.ToIntPtr(callbackHandle),
                    out info,
                    out errorCode);

                if (result != TG_STARTRESULT.TG_STARTRESULT_OK)
                    callbackHandle.Free();

                return result;
            }
            catch
            {
                callbackHandle.Free();
                throw;
            }
        }

        private static void InvokeTimerCallbackMac(IntPtr context)
        {
            var callback = GCHandle.FromIntPtr(context).Target as TimerCallback_Mac;
            callback?.Invoke();
        }

        private static void ReleaseTimerCallbackContextMac(IntPtr context)
        {
            GCHandle.FromIntPtr(context).Free();
        }

        #endregion
    }
}
