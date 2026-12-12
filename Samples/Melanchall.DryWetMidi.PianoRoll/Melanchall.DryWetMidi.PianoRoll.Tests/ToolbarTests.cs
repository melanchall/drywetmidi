using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Interaction;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class ToolbarTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ToolbarTests).Assembly);

    [Fact]
    public Task PanesHaveNoTitlesAndHelpButtons() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();

            var toolbarGrid = window.FindControl<Grid>("ToolbarGrid")!;
            var toolbarDescendants = toolbarGrid.GetVisualDescendants().ToArray();

            Assert.False(
                toolbarDescendants.OfType<TextBlock>().Any(text => text.Classes.Contains("SectionHeader")),
                "Toolbar panes must not have titles.");
            Assert.False(
                toolbarDescendants.OfType<Button>().Any(button => button.Classes.Contains("HelpButton")),
                "Toolbar panes must not have help buttons.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task PanesArePlacedInTwoRows() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();

            var timeToolGroup = window.FindControl<Border>("TimeToolGroup")!;
            var transportToolGroup = window.FindControl<Border>("TransportToolGroup")!;
            var inputEndpointComboBox = window.FindControl<ComboBox>("InputEndpointComboBox")!;
            var outputEndpointComboBox = window.FindControl<ComboBox>("OutputEndpointComboBox")!;
            var undoButton = window.FindControl<Button>("UndoButton")!;
            var snapToGridButton = window.FindControl<ToggleButton>("SnapToGridButton")!;
            var generateButton = window.GetVisualDescendants().OfType<Button>()
                .Single(button => (string?)ToolTip.GetTip(button) == "Generate notes (for example, from a scale).");

            var timeTop = GetTop(window, timeToolGroup);
            var transportTop = GetTop(window, transportToolGroup);

            Assert.True(transportTop > timeTop + timeToolGroup.Bounds.Height - 0.5, "Transport must be below the Time pane.");
            Assert.True(
                Math.Abs(transportToolGroup.Bounds.Width - timeToolGroup.Bounds.Width) < 0.5,
                "Transport pane must have the same width as the Time pane.");
            Assert.True(
                Math.Abs(GetLeft(window, transportToolGroup) - GetLeft(window, timeToolGroup)) < 0.5,
                "Transport pane must be aligned with the Time pane.");

            foreach (var bottomRowControl in new Control[] { generateButton, undoButton, snapToGridButton })
            {
                Assert.True(
                    GetTop(window, bottomRowControl) >= transportTop,
                    $"'{AutomationName(bottomRowControl)}' must be in the bottom row of the toolbar.");
            }

            Assert.True(GetTop(window, inputEndpointComboBox) < transportTop, "Input endpoint must be in the top row of the toolbar.");
            Assert.True(
                ReferenceEquals(GetToolGroup(inputEndpointComboBox), GetToolGroup(outputEndpointComboBox)),
                "Input and output endpoints must be in the same pane.");
            Assert.True(
                GetTop(window, inputEndpointComboBox) < GetTop(window, outputEndpointComboBox),
                "Input endpoint must be above the output endpoint.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task UndoAndRedoButtonsHaveOnlyImages() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();

            foreach (var buttonName in new[] { "UndoButton", "RedoButton" })
            {
                var button = window.FindControl<Button>(buttonName)!;

                Assert.True(button.Content is Image, $"{buttonName} must contain only an image.");
                Assert.False(
                    button.GetVisualDescendants().OfType<TextBlock>().Any(),
                    $"{buttonName} must not contain text.");
            }
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task SnapToGridButtonTogglesSnapping() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            window.Show();

            var snapToGridButton = window.FindControl<ToggleButton>("SnapToGridButton")!;

            Assert.True(snapToGridButton.Content is Image, "Snap to grid button must contain only an image.");
            Assert.False(
                window.GetVisualDescendants().OfType<CheckBox>().Any(checkBox => (string?)checkBox.Content == "Snap to grid"),
                "Snap to grid checkbox must be replaced with the button.");
            Assert.True(
                snapToGridButton.IsChecked == owner.IsSnappingEnabled,
                "Snap to grid button state must match the snapping option.");

            var initialSnapping = owner.IsSnappingEnabled;
            snapToGridButton.IsChecked = !initialSnapping;

            Assert.True(owner.IsSnappingEnabled == !initialSnapping, "Snap to grid button must toggle snapping.");

            owner.IsSnappingEnabled = initialSnapping;

            Assert.True(snapToGridButton.IsChecked == initialSnapping, "Snap to grid button must reflect the snapping option.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task RegionTimesFitTimePaneWithoutChangingToolbarHeight() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            window.Show();

            var toolbarGrid = window.FindControl<Grid>("ToolbarGrid")!;
            var timeToolGroup = window.FindControl<Border>("TimeToolGroup")!;
            var regionTimes = window.FindControl<TextBlock>("RegionTimes")!;
            var timeTypeComboBox = timeToolGroup.GetVisualDescendants().OfType<ComboBox>().Single();
            var toolbarHeightWithoutRegion = toolbarGrid.Bounds.Height;

            owner.SetPlaybackRegion(new MidiTimeSpan(0), new MidiTimeSpan(100000));
            window.UpdateLayout();

            Assert.True(
                Math.Abs(toolbarGrid.Bounds.Height - toolbarHeightWithoutRegion) < 0.5,
                "Toolbar height must not change when a region is selected.");
            Assert.True(regionTimes.Opacity > 0, "Region times must be shown when a region is selected.");

            var regionTimesBounds = new Rect(
                regionTimes.TranslatePoint(new Point(), timeToolGroup)!.Value,
                regionTimes.DesiredSize);

            Assert.True(
                regionTimesBounds.Bottom <= timeTypeComboBox.TranslatePoint(new Point(), timeToolGroup)!.Value.Y,
                "Region times must not overlap the time type selector.");
            Assert.True(
                regionTimesBounds.Left >= 0 && regionTimesBounds.Right <= timeToolGroup.Bounds.Width,
                "Region times must fit the Time pane horizontally.");

            owner.ClearPlaybackRegion();
            window.UpdateLayout();

            Assert.True(regionTimes.Opacity == 0, "Region times must be hidden when there is no region.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task SpaceStartsAndStopsPlayback() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            window.Show();

            // Playback may be unable to start in some environments, so the shortcut is expected to
            // have the same effect as toggling playback directly.
            owner.IsPlaying = true;
            var canStartPlayback = owner.IsPlaying;
            owner.IsPlaying = false;

            var isSpaceHandled = false;
            window.AddHandler(
                InputElement.KeyDownEvent,
                (_, e) => isSpaceHandled = e.Key == Key.Space && e.Handled,
                RoutingStrategies.Bubble,
                handledEventsToo: true);

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;

            Assert.True(canvas.Focus(), "Canvas must be able to receive focus.");

            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");

            Assert.True(isSpaceHandled, "Space must be handled as the playback shortcut.");
            Assert.True(owner.IsPlaying == canStartPlayback, "Space must start playback when it can be started.");

            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");

            Assert.True(isSpaceHandled, "Space must be handled as the playback shortcut.");
            Assert.False(owner.IsPlaying, "Space must stop playback.");

            var textBox = window.GetVisualDescendants().OfType<NumericUpDown>().First().GetVisualDescendants().OfType<TextBox>().First();

            Assert.True(textBox.Focus(), "Text box must be able to receive focus.");

            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");

            Assert.False(isSpaceHandled, "Space must not be handled as the playback shortcut while a text box is focused.");
            Assert.False(owner.IsPlaying, "Space must not start playback while a text box is focused.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    private static double GetTop(Window window, Control control) =>
        control.TranslatePoint(new Point(), window)!.Value.Y;

    private static double GetLeft(Window window, Control control) =>
        control.TranslatePoint(new Point(), window)!.Value.X;

    private static Border? GetToolGroup(Control control) =>
        control.GetVisualAncestors().OfType<Border>().FirstOrDefault(border => border.Classes.Contains("ToolGroup"));

    private static string? AutomationName(Control control) =>
        Avalonia.Automation.AutomationProperties.GetName(control) ?? ToolTip.GetTip(control) as string;
}
