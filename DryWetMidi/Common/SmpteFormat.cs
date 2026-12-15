namespace Melanchall.DryWetMidi.Common
{
    /// <summary>
    /// SMPTE format which represents the frame rate.
    /// </summary>
    public enum SmpteFormat : byte
    {
        /// <summary>
        /// 24 frames/sec.
        /// </summary>
        TwentyFour = 24,

        /// <summary>
        /// 25 frames/sec.
        /// </summary>
        TwentyFive = 25,

        /// <summary>
        /// 29.97 frames/sec (dropped 30).
        /// </summary>
        ThirtyDrop = 29,

        /// <summary>
        /// 30 frames/sec.
        /// </summary>
        Thirty = 30
    }
}
