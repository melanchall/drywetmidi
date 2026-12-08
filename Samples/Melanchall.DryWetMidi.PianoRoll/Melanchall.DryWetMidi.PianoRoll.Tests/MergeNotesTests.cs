using System;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Tools;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class MergeNotesTests
{
    private static readonly TempoMap Map = TempoMap.Default;
    private static readonly ITimeSpan GridStep = new MidiTimeSpan(100);

    private static Note Note(int pitch, long time, int velocity, int offVelocity) =>
        new Note((SevenBitNumber)pitch, 100, time)
        {
            Velocity = (SevenBitNumber)velocity,
            OffVelocity = (SevenBitNumber)offVelocity
        };

    [Fact]
    public void DefaultsMergeAdjacentNotesOfSameKey()
    {
        var result = MainWindowViewModel.ProcessNotes(
            new[] { Note(60, 0, 40, 30), Note(60, 100, 80, 90), Note(61, 100, 50, 60), Note(60, 201, 70, 70) },
            new ProcessDataWindowResult { IsMergeSelected = true }, GridStep, Map);

        var merged = Assert.Single(result, n => n.NoteNumber == (SevenBitNumber)60 && n.Time == 0);
        Assert.Equal(200, merged.Length);
        Assert.Equal((SevenBitNumber)40, merged.Velocity);
        Assert.Equal((SevenBitNumber)90, merged.OffVelocity);
        Assert.Equal(3, result.Length);
    }

    [Fact]
    public void ToleranceAndVelocityPoliciesAreApplied()
    {
        var tolerance = new MetricTimeSpan(0, 0, 0, 100);
        var gap = TimeConverter.ConvertFrom(tolerance, Map);
        var result = MainWindowViewModel.ProcessNotes(
            new[] { Note(60, 0, 40, 30), Note(60, 100 + gap, 80, 90) },
            new ProcessDataWindowResult
            {
                IsMergeSelected = true,
                Tolerance = tolerance,
                VelocityMergingPolicy = VelocityMergingPolicy.Max,
                OffVelocityMergingPolicy = VelocityMergingPolicy.Min
            }, GridStep, Map);

        var merged = Assert.Single(result);
        Assert.Equal(200 + gap, merged.Length);
        Assert.Equal((SevenBitNumber)80, merged.Velocity);
        Assert.Equal((SevenBitNumber)30, merged.OffVelocity);
    }

    [Fact]
    public void InvalidToleranceRequestsValidationOnlyForMerge()
    {
        var viewModel = new ProcessDataWindowViewModel(TimeSpanType.Midi, GridStep)
        {
            IsMergeSelected = true,
            IsSplitAtDistanceSelected = true,
            Distance = null,
            Tolerance = null
        };

        Assert.True(viewModel.ConfirmSelectionCommand.CanExecute(null));
        Assert.False(viewModel.ValidateTimeSpans());
        Assert.True(viewModel.IsToleranceValidationRequested);

        viewModel.Tolerance = new MidiTimeSpan(0);
        Assert.False(viewModel.IsToleranceValidationRequested);
        Assert.True(viewModel.ValidateTimeSpans());
    }

    [Fact]
    public void DialogUsesLibraryMergingDefaults()
    {
        var defaults = new ObjectsMergingSettings();
        var viewModel = new ProcessDataWindowViewModel(TimeSpanType.Midi, GridStep);

        Assert.Equal(defaults.Tolerance.ToString(), viewModel.Tolerance?.ToString());
        Assert.Equal(defaults.VelocityMergingPolicy, viewModel.VelocityMergingPolicy);
        Assert.Equal(defaults.OffVelocityMergingPolicy, viewModel.OffVelocityMergingPolicy);
    }

    [Fact]
    public void MissingToleranceIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => MainWindowViewModel.ProcessNotes(
            Array.Empty<Note>(), new ProcessDataWindowResult { IsMergeSelected = true, Tolerance = null }, GridStep, Map));
    }
}
