namespace Melanchall.DryWetMidi.Configuration
{
    /// <summary>
    /// Specifies whether Windows MIDI Services can be used by DryWetMIDI and, if not, why.
    /// </summary>
    /// <remarks>
    /// See <see cref="WindowsConfiguration.WindowsMidiServicesStatus"/> to learn how to get the status.
    /// </remarks>
    public enum WindowsMidiServicesStatus
    {
        /// <summary>
        /// Windows MIDI Services is available and used by DryWetMIDI.
        /// </summary>
        Available = 0,

        /// <summary>
        /// Windows MIDI Services is not used since <see cref="WindowsConfiguration.UseWindowsMidiServices"/>
        /// was set to <c>false</c> when the native MIDI API was initialized. Availability of Windows MIDI Services
        /// is not checked in this case.
        /// </summary>
        DisabledByConfiguration = 1,

        /// <summary>
        /// The version of Windows doesn't support the Windows MIDI Services API. Windows 11 25H2 or later is required.
        /// </summary>
        UnsupportedWindowsVersion = 2,

        /// <summary>
        /// The Windows MIDI Services API is not present on the system.
        /// </summary>
        ApiNotFound = 3,

        /// <summary>
        /// The system is in Legacy API mode, so MIDI 1.0 APIs are used instead of Windows MIDI Services.
        /// See <see href="https://microsoft.github.io/MIDI/kb/how-to-change-api-mode/">How to change API mode</see>.
        /// </summary>
        LegacyApiMode = 4,

        /// <summary>
        /// The system is in Hybrid Legacy API mode, which is not supported by DryWetMIDI.
        /// See <see href="https://microsoft.github.io/MIDI/kb/how-to-change-api-mode/">How to change API mode</see>.
        /// </summary>
        HybridLegacyApiMode = 5,

        /// <summary>
        /// The system is in an API mode unknown to DryWetMIDI.
        /// </summary>
        UnknownApiMode = 6,

        /// <summary>
        /// The MIDI service is turned off or couldn't be started.
        /// </summary>
        ServiceUnavailable = 7,

        /// <summary>
        /// An error occurred while checking Windows MIDI Services availability. Details are reported via
        /// the <see cref="LibraryConfiguration.LibraryActivityMessageReceived"/> event.
        /// </summary>
        InitializationFailed = 8,

        /// <summary>
        /// The current operating system is not Windows.
        /// </summary>
        UnsupportedOperatingSystem = 9,
    }
}
