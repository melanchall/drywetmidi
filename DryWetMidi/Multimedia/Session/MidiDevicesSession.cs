using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Configuration;
using System;

namespace Melanchall.DryWetMidi.Multimedia
{
    internal static class MidiDevicesSession
    {
        #region Events

        internal static event EventHandler<IntPtr>? InputEndpointAdded;
        internal static event EventHandler<IntPtr>? InputEndpointRemoved;
        internal static event EventHandler<IntPtr>? OutputEndpointAdded;
        internal static event EventHandler<IntPtr>? OutputEndpointRemoved;

        #endregion

        #region Fields

#if NET9_0_OR_GREATER
        private static readonly System.Threading.Lock _lockObject = new();
#else
        private static readonly object _lockObject = new();
#endif

        private static MidiDevicesSessionHandle? _handle;

        private static MidiDevicesSessionApi.InputEndpointCallback? _inputEndpointCallback;
        private static MidiDevicesSessionApi.OutputEndpointCallback? _outputEndpointCallback;

        #endregion

        #region Properties

#if TEST
        internal static TestCheckpoints? TestCheckpoints { get; set; }
#endif

        #endregion

        #region Methods

        public static MidiDevicesSessionHandle GetSessionHandle()
        {
            NativeApiUtilities.EnsureOsIsSupported();

            if (_handle == null || _handle.IsInvalid)
            {
                lock (_lockObject)
                {
                    if (_handle == null || _handle.IsInvalid)
                    {
                        var isLinux = CommonApi.Api_GetOsType() == CommonApi.OsType.Linux;

                        _inputEndpointCallback = isLinux ? InputEndpointCallback_Lin : InputEndpointCallback;
                        _outputEndpointCallback = isLinux ? OutputEndpointCallback_Lin : OutputEndpointCallback;

                        var processName = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
                        var openResult = MidiDevicesSessionApi.Api_OpenSession($"DryWetMIDI: {processName}", MidiConfiguration.GetConfigurationHandle(), _inputEndpointCallback, _outputEndpointCallback, out var rawHandle, out var errorCode);
                        NativeApiUtilities.HandleEndpointNativeApiResult(openResult, errorCode);

                        _handle = new MidiDevicesSessionHandle(rawHandle);

#if TEST
                        _handle.TestCheckpoints = TestCheckpoints;
#endif

                        AppDomain.CurrentDomain.DomainUnload += OnDomainUnloadOrExit;
                        AppDomain.CurrentDomain.ProcessExit += OnDomainUnloadOrExit;
                    }
                }
            }

            return _handle;
        }

        internal static void ResetSessionHandle()
        {
            if (_handle != null && !_handle.IsInvalid)
            {
                lock (_lockObject)
                {
                    if (_handle != null && !_handle.IsInvalid)
                    {
                        _handle?.Dispose();
                        _handle = null;
                    }
                }
            }
        }

        private static void OnDomainUnloadOrExit(object? sender, EventArgs e)
        {
            ResetSessionHandle();
        }

        private static void InputEndpointCallback(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
        {
            var handler = operation == MidiDevicesSessionApi.SESSION_CALLBACKOPERATION.SESSION_CALLBACKOPERATION_ENDPOINTADDED
                ? InputEndpointAdded
                : InputEndpointRemoved;

            if (handler != null)
                handler.Invoke(null, info);
            else
                InputEndpointApi.Api_DeleteEndpointInfo(info);
        }

        private static void OutputEndpointCallback(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
        {
            var handler = operation == MidiDevicesSessionApi.SESSION_CALLBACKOPERATION.SESSION_CALLBACKOPERATION_ENDPOINTADDED
                ? OutputEndpointAdded
                : OutputEndpointRemoved;

            if (handler != null)
                handler.Invoke(null, info);
            else
                OutputEndpointApi.Api_DeleteEndpointInfo(info);
        }

        private static void InputEndpointCallback_Lin(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
        {
            // An exception must not be propagated to the native session thread
            try
            {
                InputEndpointCallback(info, operation);
            }
            catch (Exception ex)
            {
                ReportEndpointCallbackException(ex);
            }
        }

        private static void OutputEndpointCallback_Lin(IntPtr info, MidiDevicesSessionApi.SESSION_CALLBACKOPERATION operation)
        {
            // An exception must not be propagated to the native session thread
            try
            {
                OutputEndpointCallback(info, operation);
            }
            catch (Exception ex)
            {
                ReportEndpointCallbackException(ex);
            }
        }

        private static void ReportEndpointCallbackException(Exception exception)
        {
            try
            {
                MidiConfiguration.ReportActivityMessage($"Endpoint added/removed handler failed: {exception}");
            }
            catch
            {
                // Exceptions thrown by activity message handlers are ignored for the same reason
            }
        }

        #endregion
    }
}
