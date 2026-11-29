using Melanchall.DryWetMidi.Core;
using System;

namespace Melanchall.DryWetMidi.Multimedia
{
    /// <summary>
    /// Replaced by <see cref="EndpointsConnectorEventCallback"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// DryWetMIDI 9.0.0 works with MIDI endpoints instead of MIDI devices, so <c>DevicesConnectorEventCallback</c> has been
    /// replaced by <see cref="EndpointsConnectorEventCallback"/>. This type exists only to report the replacement at
    /// compile time; any usage of it causes a compilation error.
    /// </para>
    /// <para>
    /// More info in the <see href="xref:a_develop_migration_to_9">Migration to 9.0.0</see> article.
    /// </para>
    /// </remarks>
    /// <param name="inputMidiEvent">MIDI event received by an input endpoint.</param>
    /// <returns>MIDI event to send to output endpoints.</returns>
    [Obsolete("OBS21", true)]
    public delegate MidiEvent DevicesConnectorEventCallback(MidiEvent inputMidiEvent);
}
