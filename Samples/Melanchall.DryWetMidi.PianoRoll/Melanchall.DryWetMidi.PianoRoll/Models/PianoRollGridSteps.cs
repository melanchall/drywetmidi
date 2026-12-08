using Melanchall.DryWetMidi.Interaction;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class PianoRollGridSteps
    {
        public ITimeSpan BlockLength { get; }

        public ITimeSpan DivisionLength { get; }

        public ITimeSpan StepLength { get; }

        public PianoRollGridSteps(
            ITimeSpan blockLength,
            ITimeSpan divisionLength,
            ITimeSpan stepLength)
        {
            BlockLength = blockLength ?? new MetricTimeSpan(0, 0, 0);
            DivisionLength = divisionLength ?? new MetricTimeSpan(0, 0, 0);
            StepLength = stepLength ?? new MetricTimeSpan(0, 0, 0);
        }
    }
}
