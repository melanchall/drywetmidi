using CommunityToolkit.Mvvm.ComponentModel;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public partial class MainWindowViewModel
    {
        private static readonly ITimeSpan[] MetricGridStepSizes = GridStepSizesInfo.GetSteps(TimeType.Metric);
        private static readonly ITimeSpan[] MusicalGridStepSizes = GridStepSizesInfo.GetSteps(TimeType.Musical);
        private static readonly ITimeSpan[] BarBeatTicksGridStepSizes = GridStepSizesInfo.GetSteps(TimeType.BarBeatTicks);
        private static readonly ITimeSpan[] BarBeatFractionGridStepSizes = GridStepSizesInfo.GetSteps(TimeType.BarBeatFraction);

        private ITimeSpan _metricGridStepSize = MetricGridStepSizes.Skip(1).First();
        private ITimeSpan _musicalGridStepSize = MusicalTimeSpan.Eighth;
        private ITimeSpan _barBeatTicksGridStepSize = MusicalTimeSpan.Eighth;
        private ITimeSpan _barBeatFractionGridStepSize = new BarBeatFractionTimeSpan(0, 0.5);

        private TimeType _timeType = TimeType.BarBeatTicks;

        [ObservableProperty]
        public partial ITimeSpan[] GridStepSizes { get; set; } = BarBeatTicksGridStepSizes;

        public ITimeSpan GridStepSize
        {
            get => GetActiveStepSizeForType(TimeType);
            set
            {
                switch (TimeType)
                {
                    case TimeType.Metric: _metricGridStepSize = value; break;
                    case TimeType.Musical: _musicalGridStepSize = value; break;
                    case TimeType.BarBeatTicks: _barBeatTicksGridStepSize = value; break;
                    case TimeType.BarBeatFraction: _barBeatFractionGridStepSize = value; break;
                    default: throw new ArgumentOutOfRangeException();
                }

                UpdateGridSteps(value);
                OnPropertyChanged(nameof(GridStepSize));
            }
        }

        [ObservableProperty]
        public partial PianoRollGridSteps GridSteps { get; set; } = new PianoRollGridSteps(
            new BarBeatTicksTimeSpan(1),
            new BarBeatTicksTimeSpan(0, 1),
            MusicalTimeSpan.Eighth);

        public TimeType[] TimeTypes { get; } = Enum.GetValues<TimeType>();

        public TimeType TimeType
        {
            get => _timeType;
            set
            {
                if (!SetProperty(ref _timeType, value))
                    return;
                _coordinateVersion++;

                foreach (var note in Notes.NotesForUi)
                {
                    note.Time = note.InteractionNote.TimeAs(PianoRollCoordinates.ToTimeSpanType(value), TempoMap);
                    note.Length = note.InteractionNote.LengthAs(PianoRollCoordinates.ToTimeSpanType(value), TempoMap);
                }

                GridStepSizes = value switch
                {
                    TimeType.Metric => MetricGridStepSizes,
                    TimeType.Musical => MusicalGridStepSizes,
                    TimeType.BarBeatTicks => BarBeatTicksGridStepSizes,
                    TimeType.BarBeatFraction => BarBeatFractionGridStepSizes,
                    _ => throw new ArgumentOutOfRangeException()
                };

                UpdateGridSteps(GetActiveStepSizeForType(value));

                OnPropertyChanged(nameof(GridStepSize));
                OnPropertyChanged(nameof(IsTimeSignatureSelectable));
                OnPropertyChanged(nameof(RegionTimes));

                NotesSelectionManager.NotifySelectionChanged();
            }
        }

        private ITimeSpan GetActiveStepSizeForType(TimeType type)
        {
            return type switch
            {
                TimeType.Metric => _metricGridStepSize,
                TimeType.Musical => _musicalGridStepSize,
                TimeType.BarBeatTicks => _barBeatTicksGridStepSize,
                TimeType.BarBeatFraction => _barBeatFractionGridStepSize,
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        private void UpdateGridSteps(ITimeSpan stepSizeValue)
        {
            GridSteps = TimeType switch
            {
                TimeType.Metric => new PianoRollGridSteps(new MetricTimeSpan(0, 0, 5), new MetricTimeSpan(0, 0, 1), stepSizeValue),
                TimeType.Musical => new PianoRollGridSteps(MusicalTimeSpan.Whole, MusicalTimeSpan.Quarter, stepSizeValue),
                TimeType.BarBeatTicks => new PianoRollGridSteps(new BarBeatTicksTimeSpan(1), new BarBeatTicksTimeSpan(0, 1), stepSizeValue),
                TimeType.BarBeatFraction => new PianoRollGridSteps(new BarBeatFractionTimeSpan(1), new BarBeatFractionTimeSpan(0, 1), stepSizeValue),
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        private TimeSpanType GetTimeSpanType()
        {
            return PianoRollCoordinates.ToTimeSpanType(TimeType);
        }
    }
}
