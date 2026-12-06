using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Multimedia;
using System;
using System.Runtime.InteropServices;

namespace Melanchall.DryWetMidi.Configuration
{
    /// <summary>
    /// Holds settings that control how DryWetMIDI uses the native MIDI API on Windows.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The settings in use are available via the <see cref="LibraryConfiguration.WindowsConfiguration"/>
    /// property. These settings are ignored on other operating systems.
    /// </para>
    /// <para>
    /// <see cref="UseWindowsMidiServices"/> and <see cref="UseWorkerThread"/> are read when the native
    /// MIDI API is initialized, that is, when the library API that requires the native MIDI API is used for
    /// the first time. Set them before that moment. <see cref="SysExBufferSize"/> and
    /// <see cref="SysExBuffersCount"/> are read when an <see cref="InputEndpoint"/> instance starts listening
    /// for events for the first time, and the buffers are kept until the instance is disposed. To apply new
    /// values to an endpoint that has already listened for events, dispose it and get a new instance.
    /// </para>
    /// </remarks>
    public sealed class WindowsConfiguration
    {
        #region Constants

        private const int DefaultSysExBufferSize = 2048;
        private const int MinSysExBufferSize = 32;

        private const int DefaultSysExBufferCount = 5;
        private const int MinSysExBufferCount = 2;

        #endregion

        #region Fields

        private int _sysExBufferSize = DefaultSysExBufferSize;
        private int _sysExBuffersCount = DefaultSysExBufferCount;

        #endregion

        /// <summary>
        /// Gets or sets whether Windows MIDI Services is preferred as the native MIDI API on Windows.
        /// The default value is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Setting this property to <c>true</c> does not guarantee that Windows MIDI Services will be used.
        /// It is used only when the API is available on the current system; see <see cref="LibraryConfiguration.GetApiType"/>.
        /// Use <see cref="WindowsMidiServicesStatus"/> to learn why Windows MIDI Services can't be used.
        /// If Windows MIDI Services is not used, WinMM is used as the native MIDI API.
        /// </para>
        /// <para>
        /// The value is read when the native MIDI API is initialized, so set it before the first use
        /// of the library API that requires the native MIDI API.
        /// </para>
        /// </remarks>
        public bool UseWindowsMidiServices
        {
            get => MidiConfiguration.UseWindowsMidiServices;
            set => MidiConfiguration.UseWindowsMidiServices = value;
        }

        /// <summary>
        /// Gets or sets whether native MIDI API operations are executed on a worker thread.
        /// The default value is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// When Windows MIDI Services is used, enabling this property runs native API operations on a dedicated
        /// background thread initialized with a Windows multithreaded apartment. This keeps those calls off the
        /// calling application's threads and provides the threading context expected by Windows MIDI Services.
        /// See <see href="https://microsoft.github.io/MIDI/kb/moving-from-winmm-to-wms">Windows MIDI Services threading guidance</see>.
        /// The worker thread is not used when another native MIDI API is selected.
        /// </para>
        /// <para>
        /// The value is read when the native MIDI API is initialized, so set it before the first use
        /// of the library API that requires the native MIDI API. Use <see cref="IsWorkerThreadUsed"/>
        /// to check whether the worker thread is actually used.
        /// </para>
        /// </remarks>
        public bool UseWorkerThread { get; set; } = true;

        /// <summary>
        /// Gets a value indicating whether native MIDI API operations are currently executed on a worker thread.
        /// </summary>
        /// <exception cref="FeatureNotAvailableException">The current operating system is not supported.</exception>
        /// <remarks>
        /// Getting this property initializes the native MIDI API if it has not been initialized yet.
        /// </remarks>
        public bool IsWorkerThreadUsed
        {
            get
            {
                NativeApiUtilities.EnsureOsIsSupported();
                MidiConfiguration.GetConfigurationHandle();
                return MidiOperationsExecutor.Instance.IsWorkerThreadUsed;
            }
        }

        /// <summary>
        /// Gets the status of Windows MIDI Services which tells whether the API is used by DryWetMIDI and,
        /// if not, why it can't be used on the current system.
        /// </summary>
        /// <remarks>
        /// <para>
        /// DryWetMIDI uses Windows MIDI Services only if this property returns <see cref="WindowsMidiServicesStatus.Available"/>;
        /// otherwise WinMM is used as the native MIDI API. Windows MIDI Services is supported in Full Windows MIDI Services
        /// API mode only.
        /// </para>
        /// <para>
        /// The status is determined when the native MIDI API is initialized, so getting this property initializes
        /// the native MIDI API if it has not been initialized yet. On operating systems other than Windows the
        /// property returns <see cref="WindowsMidiServicesStatus.UnsupportedOperatingSystem"/>.
        /// </para>
        /// </remarks>
        public WindowsMidiServicesStatus WindowsMidiServicesStatus
        {
            get
            {
                if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                    return WindowsMidiServicesStatus.UnsupportedOperatingSystem;

                return MidiConfigurationApi.Api_GetWmsStatus_Win(MidiConfiguration.GetConfigurationHandle());
            }
        }

        /// <summary>
        /// Gets or sets the size, in bytes, of each buffer used to receive system exclusive events.
        /// The default value is 2048 bytes.
        /// </summary>
        /// <remarks>
        /// This property is applicable only on Windows when <see cref="LibraryConfiguration.GetApiType"/> returns
        /// <see cref="ApiType.WinMM"/>. The value is read when an <see cref="InputEndpoint"/> instance starts
        /// listening for events for the first time, so a new value doesn't affect instances that have already
        /// listened for events, even after they stop listening. To apply a new value to such an endpoint,
        /// dispose it and get a new instance.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The value is less than 32.</exception>
        public int SysExBufferSize
        {
            get
            {
                return _sysExBufferSize;
            }
            set
            {
                ThrowIfArgument.IsLessThan(
                    nameof(value),
                    value,
                    MinSysExBufferSize,
                    $"System-exclusive event buffer size is less than {MinSysExBufferSize}.");

                _sysExBufferSize = value;
            }
        }

        /// <summary>
        /// Gets or sets the number of buffers used to receive system exclusive events.
        /// The default value is 5.
        /// </summary>
        /// <remarks>
        /// This property is applicable only on Windows when <see cref="LibraryConfiguration.GetApiType"/> returns
        /// <see cref="ApiType.WinMM"/>. The value is read when an <see cref="InputEndpoint"/> instance starts
        /// listening for events for the first time, so a new value doesn't affect instances that have already
        /// listened for events, even after they stop listening. To apply a new value to such an endpoint,
        /// dispose it and get a new instance.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The value is less than 2.</exception>
        public int SysExBuffersCount
        {
            get
            {
                return _sysExBuffersCount;
            }
            set
            {
                ThrowIfArgument.IsLessThan(
                    nameof(value),
                    value,
                    MinSysExBufferCount,
                    $"System-exclusive event buffers count is less than {MinSysExBufferCount}.");

                _sysExBuffersCount = value;
            }
        }
    }
}
