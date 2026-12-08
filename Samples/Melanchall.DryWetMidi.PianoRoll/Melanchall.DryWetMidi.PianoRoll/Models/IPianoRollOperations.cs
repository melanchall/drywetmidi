using Melanchall.DryWetMidi.Interaction;

namespace Melanchall.DryWetMidi.PianoRoll.Models
{
    public interface IPianoRollOperations
    {
        ITimeSpan XToTime(double x, TimeType? overrideTimeType = null);

        double TimeToX(ITimeSpan time);

        ITimeSpan WidthToLength(double x, double width, TimeType? overrideTimeType = null);

        MusicTheory.Note GetNote(double y);
    }
}
