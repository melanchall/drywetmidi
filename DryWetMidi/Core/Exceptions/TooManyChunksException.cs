using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// The exception that is thrown when count of chunks of a MIDI file being read exceeds
    /// <see cref="ReadingSettings.MaxChunksCount"/>.
    /// </summary>
    public sealed class TooManyChunksException : MidiException
    {
        #region Constructors

        internal TooManyChunksException(int maxCount)
            : base($"Count of chunks in the MIDI file exceeds the maximum allowed ({maxCount}).")
        {
            MaxCount = maxCount;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the maximum allowed count of chunks in a MIDI file.
        /// </summary>
        public int MaxCount { get; }

        #endregion
    }
}
