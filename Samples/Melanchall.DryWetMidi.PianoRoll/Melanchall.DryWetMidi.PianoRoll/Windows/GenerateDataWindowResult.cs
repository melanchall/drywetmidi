using Melanchall.DryWetMidi.MusicTheory;
using System.Collections.Generic;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class GenerateDataWindowResult
    {
        public bool IsGenerateByScaleSelected { get; set; }

        public IEnumerable<Interval> ScaleIntervals { get; set; }

        public NoteName ScaleRootNote { get; set; }
    }
}
