using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class PianoRollHelpTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(PianoRollHelpTests).Assembly);

    [Fact]
    public Task CornerButtonOpensAndClosesHelp() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();
            var button = window.FindControl<Button>("PianoRollHelpButton")!;
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var toolbarGrid = window.FindControl<Grid>("ToolbarGrid")!;
            Assert.Null(ToolTip.GetTip(canvas));
            Assert.IsType<Image>(button.Content);
            Assert.Equal("Open piano roll help.", ToolTip.GetTip(button));
            var undoButton = window.FindControl<Button>("UndoButton")!;
            var buttonRightCenter = button.TranslatePoint(new Point(button.Bounds.Width, button.Bounds.Height / 2), toolbarGrid)!.Value;
            var undoButtonCenter = undoButton.TranslatePoint(new Point(0, undoButton.Bounds.Height / 2), toolbarGrid)!.Value;
            Assert.True(
                Math.Abs(buttonRightCenter.X - toolbarGrid.Bounds.Width) < 0.5,
                "Help button must be at the right edge of the toolbar.");
            Assert.True(
                Math.Abs(buttonRightCenter.Y - undoButtonCenter.Y) < 0.5,
                "Help button must be in the bottom row of the toolbar.");

            var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);

            var dialog = Assert.IsType<PianoRollHelpWindow>(Assert.Single(window.OwnedWindows));
            Assert.NotNull(dialog.Icon);
            Assert.Equal("Piano roll help", dialog.Title);
            var help = dialog.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToArray();
            var sections = PianoRollHelpContent.GetSections();
            Assert.Equal("Notes drawing", help[0]);
            Assert.Equal(sections.SelectMany(section => new[] { section.Title, section.Text }), help.Take(sections.Count * 2));
            Assert.Contains(dialog.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.Text == "Notes selection" && text.FontWeight == Avalonia.Media.FontWeight.SemiBold);
            var close = dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Close");
            Assert.Equal("Close piano roll help.", ToolTip.GetTip(close));
            var closePoint = close.TranslatePoint(new Point(close.Bounds.Width / 2, close.Bounds.Height / 2), dialog)!.Value;
            dialog.MouseMove(closePoint);
            dialog.MouseDown(closePoint, MouseButton.Left);
            dialog.MouseUp(closePoint, MouseButton.Left);
            Assert.Empty(window.OwnedWindows);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task HelpDialogHeightIsLimitedAndSectionsAreScrollable() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();
            var dialog = new PianoRollHelpWindow();
            dialog.Show(window);
            dialog.UpdateLayout();

            var scrollViewer = dialog.FindControl<ScrollViewer>("SectionsScrollViewer")!;
            var close = dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Close");
            var closeBottom = close.TranslatePoint(new Point(0, close.Bounds.Height), dialog)!.Value.Y;

            Assert.True(double.IsFinite(dialog.MaxHeight), "Help dialog height is not limited.");
            Assert.True(dialog.Bounds.Height <= dialog.MaxHeight, "Help dialog is higher than its maximum height.");
            Assert.True(closeBottom <= dialog.Bounds.Height, "Close button is outside of the help dialog.");
            Assert.True(scrollViewer.Extent.Height > scrollViewer.Viewport.Height, "Help sections are not scrollable.");
            Assert.Equal(ScrollBarVisibility.Auto, scrollViewer.VerticalScrollBarVisibility);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public void HelpSectionsStartWithDrawingAndHaveTitles()
    {
        foreach (var isMacOS in new[] { false, true })
        {
            var sections = PianoRollHelpContent.GetSections(isMacOS);
            Assert.Equal(
                new[] { "Notes drawing", "Notes selection", "Notes editing", "Notes velocity", "Undo and redo", "Snapping", "Playhead", "Playback region", "Zooming", "Piano keys", "MIDI status" },
                sections.Select(section => section.Title));
            Assert.Contains("Drag across empty space to draw a note", sections[0].Text);
        }
    }

    [Fact]
    public void HelpKeysFollowOperatingSystem()
    {
        var windows = string.Join(" ", PianoRollHelpContent.GetSections(false).Select(section => section.Text));
        Assert.Contains("Ctrl+click a note", windows);
        Assert.Contains("hold Ctrl and scroll", windows);
        Assert.Contains("Hold Shift while", windows);
        Assert.Contains("Press Delete to remove", windows);
        Assert.Contains("Press Esc", windows);
        Assert.Contains("Hold Alt and drag a note up or down", windows);
        Assert.Contains("Press Ctrl+Z or click Undo", windows);
        Assert.Contains("press Ctrl+Y or click Redo", windows);
        Assert.Contains("Up to 50 edits are kept.", windows);
        Assert.DoesNotContain("⌃", windows);

        var mac = string.Join(" ", PianoRollHelpContent.GetSections(true).Select(section => section.Text));
        Assert.Contains("⌃ Control+click a note", mac);
        Assert.Contains("hold ⌃ Control and scroll", mac);
        Assert.Contains("Hold ⇧ Shift while", mac);
        Assert.Contains("Press fn+Delete (⌦) to remove", mac);
        Assert.Contains("Press esc", mac);
        Assert.Contains("Hold ⌥ Option and drag a note up or down", mac);
        Assert.Contains("Press ⌘ Command+Z or click Undo", mac);
        Assert.Contains("press ⌘ Command+⇧ Shift+Z or click Redo", mac);
        Assert.DoesNotContain("Ctrl", mac);
    }
}
