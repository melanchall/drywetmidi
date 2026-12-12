using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Melanchall.DryWetMidi.Interaction;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class TempoAndMeterTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(TempoAndMeterTests).Assembly);

    [Theory]
    [InlineData(60)]
    [InlineData(90)]
    [InlineData(240)]
    public Task ChangingTempoUpdatesPlaybackTempoMap(int bpm) => Session.Dispatch(() =>
    {
        using var owner = new MainWindowViewModel(1400);

        owner.TempoBpm = bpm;

        AssertTempo(owner, bpm);

        owner.TempoBpm = 120;

        AssertTempo(owner, 120);

        owner.TempoBpm = bpm;

        AssertTempo(owner, bpm);
    }, CancellationToken.None);

    [Theory]
    [InlineData(3, 4)]
    [InlineData(4, 8)]
    [InlineData(7, 16)]
    public Task ChangingMeterUpdatesPlaybackTempoMap(int numerator, int denominator) => Session.Dispatch(() =>
    {
        using var owner = new MainWindowViewModel(1400);

        owner.TimeSignatureNumerator = numerator;
        owner.TimeSignatureDenominator = denominator;

        AssertTimeSignature(owner, numerator, denominator);

        owner.TimeSignatureNumerator = 4;
        owner.TimeSignatureDenominator = 4;

        AssertTimeSignature(owner, 4, 4);

        owner.TimeSignatureNumerator = numerator;
        owner.TimeSignatureDenominator = denominator;

        AssertTimeSignature(owner, numerator, denominator);
    }, CancellationToken.None);

    [Fact]
    public Task ChangingMeterMovesBarLinesOfGrid() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.TimeType = TimeType.BarBeatTicks;
            window.Show();

            var grid = window.FindControl<PianoRollGrid>("PianoRollGrid")!;
            var mainTicksColor = ((ISolidColorBrush)grid.MainTicksBrush).Color;
            var oldBarLineX = owner.TimeToX(new BarBeatTicksTimeSpan(1));

            owner.TimeSignatureNumerator = 3;

            var newBarLineX = owner.TimeToX(new BarBeatTicksTimeSpan(1));
            Assert.True(newBarLineX < oldBarLineX, $"Bar of 3/4 meter ({newBarLineX}) is not shorter than bar of 4/4 meter ({oldBarLineX}).");

            using var frame = window.CaptureRenderedFrame()!;

            Assert.True(
                mainTicksColor == GetGridPixel(frame, window, grid, newBarLineX),
                "Bar line of the grid is not drawn at the end of the first bar of the new meter.");
            Assert.True(
                mainTicksColor != GetGridPixel(frame, window, grid, oldBarLineX),
                "Bar line of the grid is still drawn at the end of the first bar of the old meter.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task ChangingTempoMovesSecondLinesOfGrid() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.TimeType = TimeType.Metric;
            window.Show();

            var grid = window.FindControl<PianoRollGrid>("PianoRollGrid")!;
            var mainTicksColor = ((ISolidColorBrush)grid.MainTicksBrush).Color;
            var oldBlockLineX = owner.TimeToX(new MetricTimeSpan(0, 0, 5));

            owner.TempoBpm = 60;

            var newBlockLineX = owner.TimeToX(new MetricTimeSpan(0, 0, 5));
            Assert.True(newBlockLineX < oldBlockLineX, $"5 seconds at 60 BPM ({newBlockLineX}) are not shorter than at 120 BPM ({oldBlockLineX}).");

            using var frame = window.CaptureRenderedFrame()!;

            Assert.True(
                mainTicksColor == GetGridPixel(frame, window, grid, newBlockLineX),
                "Main line of the grid is not drawn at 5 seconds of the new tempo.");
            Assert.True(
                mainTicksColor != GetGridPixel(frame, window, grid, oldBlockLineX),
                "Main line of the grid is still drawn at 5 seconds of the old tempo.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    private static void AssertTempo(MainWindowViewModel owner, int bpm)
    {
        var expectedTempo = Tempo.FromBeatsPerMinute(bpm);
        var actualTempo = owner.MediaCenter.TempoMap.GetTempoAtTime((MidiTimeSpan)0);

        Assert.True(expectedTempo == actualTempo, $"Tempo of the playback is {actualTempo} instead of {expectedTempo}.");
    }

    private static void AssertTimeSignature(MainWindowViewModel owner, int numerator, int denominator)
    {
        var expectedTimeSignature = new TimeSignature(numerator, denominator);
        var actualTimeSignature = owner.MediaCenter.TempoMap.GetTimeSignatureAtTime((MidiTimeSpan)0);

        Assert.True(
            expectedTimeSignature == actualTimeSignature,
            $"Time signature of the playback is {actualTimeSignature} instead of {expectedTimeSignature}.");
    }

    private static Color GetGridPixel(WriteableBitmap frame, Window window, PianoRollGrid grid, double x)
    {
        var pianoRollScrollViewer = window.FindControl<ScrollViewer>("ScrollC")!;
        var visibleCenterY = pianoRollScrollViewer.TranslatePoint(
            new Point(0, pianoRollScrollViewer.Viewport.Height / 2),
            window)!.Value.Y;
        var gridLineX = grid.TranslatePoint(new Point(x, 0), window)!.Value.X;

        return RenderingTests.GetPixel(frame, (int)gridLineX, (int)visibleCenterY);
    }
}
