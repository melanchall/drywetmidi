using System;

namespace Melanchall.DryWetMidi.Multimedia
{
    /// <summary>
    /// Replaced by <see cref="EndpointsConnectorUtilities"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// DryWetMIDI 9.0.0 works with MIDI endpoints instead of MIDI devices, so <c>DevicesConnectorUtilities</c> has been
    /// replaced by <see cref="EndpointsConnectorUtilities"/>. This type exists only to report the replacement at
    /// compile time; any usage of it causes a compilation error.
    /// </para>
    /// <para>
    /// More info in the <see href="xref:a_develop_migration_to_9">Migration to 9.0.0</see> article.
    /// </para>
    /// </remarks>
    [Obsolete("OBS21", true)]
    public static class DevicesConnectorUtilities
    {
    }
}
