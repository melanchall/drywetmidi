using Melanchall.DryWetMidi.Interaction;
using System.Collections.Generic;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    internal static class GridStepSizesInfo
    {
        private static readonly Dictionary<ITimeSpan, string> MusicalStepSizes = new()
        {
            [MusicalTimeSpan.Half] = "1/2",
            [MusicalTimeSpan.Quarter] = "1/4",
            [MusicalTimeSpan.Eighth] = "1/8",
            [MusicalTimeSpan.Eighth.Triplet()] = "1/8 Triplet",
            [MusicalTimeSpan.Sixteenth] = "1/16",
            [MusicalTimeSpan.Sixteenth.Triplet()] = "1/16 Triplet",
            [MusicalTimeSpan.ThirtySecond] = "1/32",
            [MusicalTimeSpan.ThirtySecond.Triplet()] = "1/32 Triplet",
            [MusicalTimeSpan.SixtyFourth] = "1/64",
        };

        private static readonly Dictionary<TimeType, Dictionary<ITimeSpan, string>> StepSizesToDisplayNames = new()
        {
            [TimeType.Metric] = new Dictionary<ITimeSpan, string>
            {
                [new MetricTimeSpan(0, 0, 1)] = "1 s",
                [new MetricTimeSpan(0, 0, 0, 500)] = "500 ms",
                [new MetricTimeSpan(0, 0, 0, 200)] = "200 ms",
                [new MetricTimeSpan(0, 0, 0, 100)] = "100 ms",
                [new MetricTimeSpan(0, 0, 0, 50)] = "50 ms",
            },
            [TimeType.Musical] = MusicalStepSizes,
            [TimeType.BarBeatTicks] = MusicalStepSizes,
            [TimeType.BarBeatFraction] = new Dictionary<ITimeSpan, string>
            {
                [MusicalTimeSpan.Half] = "1/2",
                [new BarBeatFractionTimeSpan(0, 1)] = "1 beat",
                [new BarBeatFractionTimeSpan(0, 0.5)] = "1/2 beats",
                [new BarBeatFractionTimeSpan(0, 0.25)] = "1/4 beats",
                [new BarBeatFractionTimeSpan(0, 0.125)] = "1/8 beats",
                [new BarBeatFractionTimeSpan(0, 0.0625)] = "1/16 beats",
            },
        };

        public static readonly Dictionary<ITimeSpan, string> StepSizesToDisplayNamesFlat = StepSizesToDisplayNames
            .SelectMany(kv => kv.Value)
            .DistinctBy(kv => kv.Key)
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        public static ITimeSpan[] GetSteps(TimeType timeType) => StepSizesToDisplayNames[timeType]
            .Keys
            .ToArray();
    }
}
