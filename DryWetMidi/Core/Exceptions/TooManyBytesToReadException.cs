using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// The exception that is thrown when count of bytes to process while reading MIDI data exceeds
    /// <see cref="ReadingSettings.MaxBytesToRead"/>.
    /// </summary>
    public sealed class TooManyBytesToReadException : MidiException
    {
        #region Constructors

        internal TooManyBytesToReadException(long bytesCount, long maxBytesCount)
            : base($"Count of bytes to read ({bytesCount}) exceeds the maximum allowed ({maxBytesCount}).")
        {
            BytesCount = bytesCount;
            MaxBytesCount = maxBytesCount;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the count of bytes that the reader has processed or should process at the moment of the error.
        /// </summary>
        public long BytesCount { get; }

        /// <summary>
        /// Gets the maximum allowed count of bytes to read.
        /// </summary>
        public long MaxBytesCount { get; }

        #endregion
    }
}
