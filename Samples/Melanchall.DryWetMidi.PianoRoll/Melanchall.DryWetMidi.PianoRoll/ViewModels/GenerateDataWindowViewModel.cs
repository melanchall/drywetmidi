using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Melanchall.DryWetMidi.MusicTheory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public record ScaleIntervalsInfo(string DisplayName, IEnumerable<Interval> Intervals);

    public sealed partial class GenerateDataWindowViewModel : ViewModelBase
    {
        public GenerateDataWindowViewModel()
        {
            SelectedScaleIntervals = ScaleIntervals.First();
        }

        [ObservableProperty]
        public partial bool IsGenerateByScaleSelected { get; set; }

        public ScaleIntervalsInfo[] ScaleIntervals { get; } = typeof(ScaleIntervals)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsInitOnly && typeof(IEnumerable<Interval>).IsAssignableFrom(f.FieldType))
            .Select(f => new ScaleIntervalsInfo(f.Name, (IEnumerable<Interval>)f.GetValue(null)!))
            .ToArray();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SelectedScaleIntervalsString))]
        public partial ScaleIntervalsInfo SelectedScaleIntervals { get; set; }

        public string SelectedScaleIntervalsString => string.Join(", ", SelectedScaleIntervals.Intervals.Select(i => i.ToString()));

        public NoteName[] ScaleRootNotes { get; } = Enum
            .GetValues<NoteName>();

        [ObservableProperty]
        public partial NoteName SelectedScaleRootNote { get; set; } = NoteName.C;

        [RelayCommand]
        private void ConfirmSelection(Window window)
        {
            var result = new GenerateDataWindowResult
            {
                IsGenerateByScaleSelected = IsGenerateByScaleSelected,
                ScaleIntervals = SelectedScaleIntervals.Intervals,
                ScaleRootNote = SelectedScaleRootNote
            };

            window.Close(result);
        }
    }
}
