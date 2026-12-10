using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class MidiStatusTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(MidiStatusTests).Assembly);

    [Fact]
    public void AllFunctionsAvailable()
    {
        var status = MidiFunctionsStatus.Create(null, null);

        Assert.True(status.AreAllFunctionsAvailable);
        Assert.False(status.HasUnavailableFunctions);
        Assert.Equal("All MIDI functions OK", status.Text);
        Assert.Empty(status.UnavailableFunctionsDescription);
    }

    [Fact]
    public void EndpointsUnavailable()
    {
        var status = MidiFunctionsStatus.Create("DryWetMIDI supports MIDI endpoints only on Windows and macOS.", null);

        Assert.False(status.AreAllFunctionsAvailable);
        Assert.Equal("Some MIDI functions are not available", status.Text);
        Assert.StartsWith(
            "Working with MIDI endpoints is not available: DryWetMIDI supports MIDI endpoints only on Windows and macOS. ",
            status.UnavailableFunctionsDescription);
        Assert.Contains("output endpoint", status.UnavailableFunctionsDescription);
        Assert.Contains("input endpoint", status.UnavailableFunctionsDescription);
    }

    [Fact]
    public void EndpointsWatcherUnavailable()
    {
        var status = MidiFunctionsStatus.Create(null, "the endpoints watcher API is not supported");

        Assert.False(status.AreAllFunctionsAvailable);
        Assert.Equal("Some MIDI functions are not available", status.Text);
        Assert.StartsWith(
            "Watching MIDI endpoints is not available: the endpoints watcher API is not supported. ",
            status.UnavailableFunctionsDescription);
    }

    [Fact]
    public Task StatusIsShownFirstInBottomPanel() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var status = owner.MediaCenter.MidiFunctionsStatus;
            window.Show();

            var statusPanel = window.FindControl<StackPanel>("MidiStatusPanel")!;
            var okIcon = window.FindControl<Viewbox>("MidiFunctionsOkIcon")!;
            var warningIcon = window.FindControl<Viewbox>("MidiFunctionsWarningIcon")!;
            var statusText = window.FindControl<TextBlock>("MidiFunctionsStatusText")!;
            var selectionText = window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "No notes selected");

            Assert.Equal(0, Grid.GetColumn(statusPanel));
            Assert.True(
                statusPanel.TranslatePoint(new Point(), window)!.Value.X < selectionText.TranslatePoint(new Point(), window)!.Value.X,
                "MIDI status must be on the left of the selection info.");
            Assert.Equal(status.Text, statusText.Text);
            Assert.Equal(status.AreAllFunctionsAvailable, okIcon.IsVisible);
            Assert.Equal(status.HasUnavailableFunctions, warningIcon.IsVisible);
            Assert.Equal(status.UnavailableFunctionsDescription, ToolTip.GetTip(warningIcon));
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);
}
