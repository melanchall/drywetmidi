using Melanchall.DryWetMidi.Interaction;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public static class PianoRollCoordinates
    {
        public const double RowHeight = 20;
        public const int TotalRows = 128;
        public const double MinNoteWidth = 10;

        public static TimeSpanType ToTimeSpanType(TimeType type) => type switch
        {
            TimeType.Metric => TimeSpanType.Metric,
            TimeType.Musical => TimeSpanType.Musical,
            TimeType.BarBeatTicks => TimeSpanType.BarBeatTicks,
            TimeType.BarBeatFraction => TimeSpanType.BarBeatFraction,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}
