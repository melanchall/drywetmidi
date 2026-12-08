using System;
using System.Linq;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Tools;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class SplitNotesTests
{
    private static readonly TempoMap Map = TempoMap.Default;
    private static readonly ITimeSpan GridStep = new MidiTimeSpan(100);

    private static (long Time, long Length)[] Split(ProcessDataWindowResult options, long time = 50, long length = 400) =>
        MainWindowViewModel.SplitNotes(new[] { new Note((Melanchall.DryWetMidi.Common.SevenBitNumber)60, length, time) },
                options, GridStep, Map)
            .Select(note => (note.Time, note.Length)).ToArray();

    [Fact]
    public void GridUsesCurrentStepAndIsAnchoredToZero()
    {
        var actual = Split(new ProcessDataWindowResult { IsSplitByGridSelected = true });
        Assert.Equal(new[] { (50L, 50L), (100L, 100L), (200L, 100L), (300L, 100L), (400L, 50L) }, actual);
    }

    [Theory]
    [InlineData(100, 4)]
    [InlineData(200, 2)]
    public void StepStartsAtEachNote(int step, int count)
    {
        var actual = Split(new ProcessDataWindowResult
        {
            IsSplitByStepSelected = true, Step = new MidiTimeSpan(step)
        });
        Assert.Equal(Enumerable.Range(0, count).Select(i => (50L + i * step, (long)step)), actual);
    }

    [Theory]
    [InlineData(LengthedObjectTarget.Start, 150, 300)]
    [InlineData(LengthedObjectTarget.End, 350, 100)]
    public void DistanceUsesSelectedOrigin(LengthedObjectTarget from, long secondTime, long secondLength)
    {
        var actual = Split(new ProcessDataWindowResult
        {
            IsSplitAtDistanceSelected = true, Distance = GridStep, From = from
        });
        Assert.Equal(new[] { (50L, secondTime - 50), (secondTime, secondLength) }, actual);
    }

    [Fact]
    public void DistanceCanUseMetricTimeSpan()
    {
        var distance = new MetricTimeSpan(0, 0, 0, 100);
        var distanceTicks = TimeConverter.ConvertFrom(distance, Map);
        var notes = new[] { new Note((Melanchall.DryWetMidi.Common.SevenBitNumber)60, distanceTicks * 2, 0) };
        var actual = MainWindowViewModel.SplitNotes(notes, new ProcessDataWindowResult
        {
            IsSplitAtDistanceSelected = true, Distance = distance, From = LengthedObjectTarget.Start
        }, GridStep, Map);
        Assert.Equal(new[] { distanceTicks, distanceTicks }, actual.Select(note => note.Length));
    }

    [Theory]
    [InlineData(LengthedObjectTarget.Start, 100, 150)]
    [InlineData(LengthedObjectTarget.End, 300, 350)]
    public void RatioUsesSelectedOrigin(LengthedObjectTarget from, long firstLength, long secondTime)
    {
        var actual = Split(new ProcessDataWindowResult
        {
            IsSplitAtDistanceSelected = true, SplitByRatio = true, Ratio = 0.25,
            LengthType = TimeSpanType.Midi, From = from
        });
        Assert.Equal(new[] { (50L, firstLength), (secondTime, 400 - firstLength) }, actual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void BoundaryRatiosLeaveNoteIntact(double ratio)
    {
        var actual = Split(new ProcessDataWindowResult
        {
            IsSplitAtDistanceSelected = true, SplitByRatio = true, Ratio = ratio,
            LengthType = TimeSpanType.Midi, From = LengthedObjectTarget.End
        });
        Assert.Equal(new[] { (50L, 400L) }, actual);
    }

    [Fact]
    public void PartsNumberUsesSelectedCount()
    {
        var actual = Split(new ProcessDataWindowResult
        {
            IsSplitByPartsNumberSelected = true, PartsNumber = 4, LengthType = TimeSpanType.Midi
        });
        Assert.Equal(new[] { (50L, 100L), (150L, 100L), (250L, 100L), (350L, 100L) }, actual);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LengthTypeAffectsSplitsAcrossTempoChanges(bool byRatio)
    {
        using var manager = new TempoMapManager();
        manager.SetTempo(200, Tempo.FromBeatsPerMinute(60));
        var map = manager.TempoMap;

        var options = new ProcessDataWindowResult
        {
            IsSplitAtDistanceSelected = byRatio, SplitByRatio = byRatio, Ratio = 0.5,
            IsSplitByPartsNumberSelected = !byRatio, PartsNumber = 2,
            From = LengthedObjectTarget.Start, LengthType = TimeSpanType.Midi
        };
        var notes = new[] { new Note((Melanchall.DryWetMidi.Common.SevenBitNumber)60, 400, 0) };
        var midi = MainWindowViewModel.SplitNotes(notes, options, GridStep, map);
        options.LengthType = TimeSpanType.Metric;
        var metric = MainWindowViewModel.SplitNotes(notes, options, GridStep, map);

        Assert.Equal(200, midi[0].Length);
        Assert.True(metric[0].Length > midi[0].Length);
        Assert.Equal(400, metric.Sum(n => n.Length));
    }

    [Fact]
    public void NonPositiveExplicitStepIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Split(new ProcessDataWindowResult
        {
            IsSplitByStepSelected = true, Step = new MidiTimeSpan(0)
        }));
    }

    [Fact]
    public void InvalidDistanceCanBeSubmittedAndRequestsValidation()
    {
        var viewModel = new ProcessDataWindowViewModel(TimeSpanType.Midi, GridStep)
        {
            IsSplitSelected = true,
            IsSplitAtDistanceSelected = true,
            Distance = null
        };
        Assert.False(viewModel.ValidateTimeSpans());

        Assert.True(viewModel.IsDistanceValidationRequested);
    }

    [Fact]
    public void InvalidStepCanBeSubmittedAndRequestsValidation()
    {
        var viewModel = new ProcessDataWindowViewModel(TimeSpanType.Midi, GridStep)
        {
            IsSplitSelected = true,
            IsSplitByStepSelected = true,
            Step = null
        };
        Assert.False(viewModel.ValidateTimeSpans());

        Assert.True(viewModel.IsStepValidationRequested);
    }

    [Fact]
    public void ValidTimeSpanClearsRequestedValidation()
    {
        var viewModel = new ProcessDataWindowViewModel(TimeSpanType.Midi, GridStep)
        {
            IsDistanceValidationRequested = true,
            IsStepValidationRequested = true
        };

        viewModel.Distance = new MidiTimeSpan(200);
        viewModel.Step = new MidiTimeSpan(200);

        Assert.False(viewModel.IsDistanceValidationRequested);
        Assert.False(viewModel.IsStepValidationRequested);
    }
}
