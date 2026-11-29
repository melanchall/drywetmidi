using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Multimedia;
using System;

namespace Melanchall.DryWetMidi.Configuration
{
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
        /// Setting this property to <c>true</c> does not guarantee that Windows MIDI Services will be used.
        /// It is used only when the API is available on the current system; see <see cref="GetApiType"/>.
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
        /// When Windows MIDI Services is used, enabling this property runs native API operations on a dedicated
        /// background thread initialized with a Windows multithreaded apartment. This keeps those calls off the
        /// calling application's threads and provides the threading context expected by Windows MIDI Services.
        /// See <see href="https://microsoft.github.io/MIDI/kb/moving-from-winmm-to-wms">Windows MIDI Services threading guidance</see>.
        /// The worker thread is not used when another native MIDI API is selected.
        /// </remarks>
        public bool UseWorkerThread { get; set; } = true;

        /// <summary>
        /// Gets a value indicating whether native MIDI API operations are currently executed on a worker thread.
        /// </summary>
        /// <exception cref="FeatureNotAvailableException">The current operating system is not supported.</exception>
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
        /// Gets or sets the size, in bytes, of each buffer used to receive system exclusive events.
        /// The default value is 2048 bytes.
        /// </summary>
        /// <remarks>
        /// This property is applicable only on Windows when <see cref="LibraryConfiguration.GetApiType"/> returns
        /// <see cref="ApiType.WinMM"/>.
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
        /// <see cref="ApiType.WinMM"/>.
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
