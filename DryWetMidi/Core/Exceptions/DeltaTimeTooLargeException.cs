using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// The exception that is thrown when delta-time of an event being read exceeds
    /// <see cref="ReadingSettings.MaxDeltaTime"/>.
    /// </summary>
    public sealed class DeltaTimeTooLargeException : MidiException
    {
        #region Constructors

        internal DeltaTimeTooLargeException(long deltaTime, long maxDeltaTime)
            : base($"Delta-time of an event ({deltaTime}) exceeds the maximum allowed ({maxDeltaTime}).")
        {
            DeltaTime = deltaTime;
            MaxDeltaTime = maxDeltaTime;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the delta-time of the event.
        /// </summary>
        public long DeltaTime { get; }

        /// <summary>
        /// Gets the maximum allowed delta-time.
        /// </summary>
        public long MaxDeltaTime { get; }

        #endregion
    }
}
