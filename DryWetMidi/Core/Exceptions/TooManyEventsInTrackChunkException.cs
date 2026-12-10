using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// The exception that is thrown when count of events in a track chunk being read exceeds
    /// <see cref="ReadingSettings.MaxEventsCountPerTrackChunk"/>.
    /// </summary>
    public sealed class TooManyEventsInTrackChunkException : MidiException
    {
        #region Constructors

        internal TooManyEventsInTrackChunkException(int maxCount)
            : base($"Count of events in a track chunk exceeds the maximum allowed ({maxCount}).")
        {
            MaxCount = maxCount;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the maximum allowed count of events in a track chunk.
        /// </summary>
        public int MaxCount { get; }

        #endregion
    }
}
