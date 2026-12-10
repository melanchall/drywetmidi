using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// The exception that is thrown when count of events in all track chunks of a MIDI file being read
    /// exceeds <see cref="ReadingSettings.MaxEventsCount"/>.
    /// </summary>
    public sealed class TooManyEventsException : MidiException
    {
        #region Constructors

        internal TooManyEventsException(int maxCount)
            : base($"Count of events in the MIDI file exceeds the maximum allowed ({maxCount}).")
        {
            MaxCount = maxCount;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the maximum allowed count of events in a MIDI file.
        /// </summary>
        public int MaxCount { get; }

        #endregion
    }
}
