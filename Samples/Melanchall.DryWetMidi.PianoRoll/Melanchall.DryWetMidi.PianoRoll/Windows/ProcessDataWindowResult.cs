using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Tools;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class ProcessDataWindowResult
    {
        public bool IsSplitSelected { get; set; }

        public bool IsMergeSelected { get; set; }

        public bool IsQuantizeSelected { get; set; }

        public QuantizingSettings QuantizingSettings { get; set; } = new QuantizingSettings();

        public bool IsSplitByGridSelected { get; set; }

        public bool IsSplitByPartsNumberSelected { get; set; }

        public bool IsSplitAtDistanceSelected { get; set; }

        public bool IsSplitByStepSelected { get; set; }

        public int PartsNumber { get; set; }

        public TimeSpanType LengthType { get; set; }

        public bool SplitByRatio { get; set; }

        public ITimeSpan? Distance { get; set; }

        public ITimeSpan? Step { get; set; }

        public double Ratio { get; set; }

        public LengthedObjectTarget From { get; set; }

        public ITimeSpan? Tolerance { get; set; } = new ObjectsMergingSettings().Tolerance;

        public VelocityMergingPolicy VelocityMergingPolicy { get; set; } = new ObjectsMergingSettings().VelocityMergingPolicy;

        public VelocityMergingPolicy OffVelocityMergingPolicy { get; set; } = new ObjectsMergingSettings().OffVelocityMergingPolicy;
    }
}
