using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// The exception that is thrown when size of the data of a system exclusive or meta event being read
    /// exceeds <see cref="ReadingSettings.MaxEventDataSize"/>.
    /// </summary>
    public sealed class EventDataTooLargeException : MidiException
    {
        #region Constructors

        internal EventDataTooLargeException(int size, int maxSize)
            : base($"Size of an event's data ({size} bytes) exceeds the maximum allowed ({maxSize} bytes).")
        {
            Size = size;
            MaxSize = maxSize;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the size of the event's data declared in the MIDI data.
        /// </summary>
        public int Size { get; }

        /// <summary>
        /// Gets the maximum allowed size of an event's data.
        /// </summary>
        public int MaxSize { get; }

        #endregion
    }
}
