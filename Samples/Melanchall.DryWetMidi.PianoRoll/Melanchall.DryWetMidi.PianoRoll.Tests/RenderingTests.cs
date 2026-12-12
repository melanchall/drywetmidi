using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Controls.Shapes;
using Avalonia.VisualTree;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Melanchall.DryWetMidi.PianoRoll.Tests.RenderingTestApp))]

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public static class RenderingTestApp
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public class RenderingTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(RenderingTests).Assembly);

    [Theory]
    [InlineData("Generate", typeof(GenerateDataWindow))]
    [InlineData("Process", typeof(ProcessDataWindow))]
    public Task ScreenshotDialogOpensAndSignalsReadiness(string screenshot, Type dialogType) => Session.Dispatch(() =>
    {
        var window = new MainWindow();
        var isReady = false;

        try
        {
            window.Show();
            window.ShowScreenshotDialog(screenshot, () => isReady = true);

            Assert.True(isReady, $"{screenshot} dialog did not signal readiness.");
            Assert.IsType(dialogType, Assert.Single(window.OwnedWindows));
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(5)]
    public Task PlayheadMarkerTracksClicksAndZoom(double zoom) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.ZoomX = zoom;
            window.Show();
            using var initial = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var marker = window.FindControl<Path>("PlayheadMarker")!;
            var playhead = window.FindControl<Border>("Playhead")!;
            var initialTip = marker.TranslatePoint(new Point(6, 9), window)!.Value;
            var initialLine = playhead.TranslatePoint(new Point(1.5, 0), window)!.Value;
            Assert.InRange(Math.Abs(initialTip.X - initialLine.X), 0, 0.1);
            Assert.InRange(Math.Abs(initialTip.Y - initialLine.Y), 0, 0.1);
            Assert.True(marker.TranslatePoint(new Point(0, 0), window)!.Value.Y >=
                        window.FindControl<ScrollViewer>("ScrollRuler")!.TranslatePoint(new Point(), window)!.Value.Y);
            Assert.True(marker.TranslatePoint(new Point(0, 0), window)!.Value.X <
                        window.FindControl<ScrollViewer>("ScrollRuler")!.TranslatePoint(new Point(), window)!.Value.X);
            var point = canvas.TranslatePoint(new Point(200, 10), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            using var frame = window.CaptureRenderedFrame();
            Assert.True(((TranslateTransform)marker.RenderTransform!).X > 1.5);
            var tip = marker.TranslatePoint(new Point(6, 9), window)!.Value;
            var line = playhead.TranslatePoint(new Point(1.5, 0), window)!.Value;
            Assert.InRange(Math.Abs(tip.X - line.X), 0, 0.1);
            Assert.False(((Control)marker.Parent!).IsHitTestVisible);
            Assert.Same(playhead.Background, marker.Fill);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(5)]
    public Task SnappedPlayheadIsCenteredOnGridLine(double zoom) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.ZoomX = zoom;
            owner.IsSnappingEnabled = true;
            window.Show();
            using var initial = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var grid = window.FindControl<PianoRollGrid>("PianoRollGrid")!;
            var playhead = window.FindControl<Border>("Playhead")!;

            var start = playhead.TranslatePoint(new Point(1.5, 0), window)!.Value;
            Assert.InRange(Math.Abs(start.X - grid.TranslatePoint(new Point(0, 0), window)!.Value.X), 0, 0.01);

            var point = canvas.TranslatePoint(new Point(203, 10), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            using var frame = window.CaptureRenderedFrame();

            var snappedX = owner.SnapX(203, out _);
            Assert.NotEqual(203, snappedX);
            var gridLine = grid.TranslatePoint(new Point(snappedX, 0), window)!.Value;
            var center = playhead.TranslatePoint(new Point(1.5, 0), window)!.Value;
            Assert.InRange(Math.Abs(center.X - gridLine.X), 0, 0.01);
            var left = playhead.TranslatePoint(new Point(0, 0), window)!.Value;
            Assert.InRange(center.X - left.X, 1.49, 1.51);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task TransportButtonsMatchToolButtonHeight() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();
            var buttons = window.GetVisualDescendants().OfType<Button>().ToArray();
            var height = buttons.First(button => button.Classes.Contains("ToolButton")).Height;
            var transportButtons = buttons.Where(button => button.Classes.Contains("Transport")).ToArray();
            Assert.Equal(4, transportButtons.Length);
            foreach (var button in transportButtons)
            {
                Assert.Equal(height, button.Height);
                Assert.Equal(height, button.Width);
            }
            var toolTops = buttons.Where(button => button.Classes.Contains("ToolButton"))
                .Select(button => button.TranslatePoint(new Point(), window)!.Value.Y).Distinct().OrderBy(y => y).ToArray();
            var transportTops = transportButtons
                .Select(button => button.TranslatePoint(new Point(), window)!.Value.Y).Distinct().OrderBy(y => y).ToArray();
            Assert.Equal(toolTops, transportTops);
            var transportLefts = transportButtons
                .Select(button => button.TranslatePoint(new Point(), window)!.Value.X).Distinct().OrderBy(x => x).ToArray();
            Assert.Equal(4, transportLefts.Length);
            var transportGaps = transportLefts.Skip(1).Zip(transportLefts, (right, left) => right - left).ToArray();
            Assert.True(
                transportGaps.All(gap => gap > height && Math.Abs(gap - transportGaps[0]) <= 1),
                $"Transport buttons must be placed in a single row with equal gaps: {string.Join(", ", transportGaps)}.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task ScaleIntervalsDisplayDoesNotRespondToPointer() => Session.Dispatch(() =>
    {
        var dialog = new GenerateDataWindow();
        try
        {
            dialog.Show();
            var intervals = dialog.GetVisualDescendants().OfType<Border>()
                .Single(border => border.Classes.Contains("SubCard"));
            Assert.False(intervals.IsHitTestVisible);
        }
        finally
        {
            dialog.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task UnselectedTopRowNoteUsesDividerAsTopEdge() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var model = new NoteViewModel(owner) { Row = 0, X = 100, Width = 100 };
            owner.Notes.Add(model);
            window.Show();
            using var frame = window.CaptureRenderedFrame()!;
            var note = window.GetVisualDescendants().OfType<NoteControl>().Single();
            var top = note.TranslatePoint(new Point(50, 0), window)!.Value;
            var x = (int)top.X;
            var y = (int)top.Y;
            Assert.False(model.IsSelected);
            Assert.Equal(Color.Parse("#181818"), GetPixel(frame, x, y - 1));
            Assert.NotEqual(Color.Parse("#181818"), GetPixel(frame, x, y));
            Assert.Equal(GetNoteBorderColor(model), GetPixel(frame, x, y + (int)PianoRollCoordinates.RowHeight - 1));
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task SelectedNoteIsOrangeWithoutBottomBar() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var model = new NoteViewModel(owner) { Row = 2, X = 100, Width = 100 };
            owner.Notes.Add(model);
            window.Show();
            using var unselectedFrame = window.CaptureRenderedFrame()!;

            var note = window.GetVisualDescendants().OfType<NoteControl>().Single();
            var top = note.TranslatePoint(new Point(50, 0), window)!.Value;
            var x = (int)top.X;
            var y = (int)top.Y;
            var blueColor = VelocityToBrushConverter.GetColor(Color.Parse("#5295D0"), model.Velocity);
            var orangeColor = VelocityToBrushConverter.GetColor(Color.Parse("#FF8208"), model.Velocity);

            Assert.Equal(blueColor, GetPixel(unselectedFrame, x, y + 10));

            owner.NotesSelectionManager.SelectSingleNote(model);
            using var selectedFrame = window.CaptureRenderedFrame()!;

            for (var offsetY = 3; offsetY < PianoRollCoordinates.RowHeight - 2; offsetY++)
            {
                Assert.Equal(orangeColor, GetPixel(selectedFrame, x, y + offsetY));
            }

            Assert.Equal(GetNoteBorderColor(model), GetPixel(selectedFrame, x, y + (int)PianoRollCoordinates.RowHeight - 1));
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ChangingVelocityKeepsNoteTopBorder(bool isNoteSelected) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var model = new NoteViewModel(owner) { Row = 2, X = 100, Width = 100 };
            owner.Notes.Add(model);
            if (isNoteSelected)
                owner.NotesSelectionManager.SelectSingleNote(model);

            window.Show();
            using var initialFrame = window.CaptureRenderedFrame()!;

            var note = window.GetVisualDescendants().OfType<NoteControl>().Single();
            var noteTop = note.TranslatePoint(new Point(20, 0), window)!.Value;
            var start = note.TranslatePoint(new Point(70, 10), window)!.Value;
            var end = start - new Vector(0, 20);
            var initialVelocity = model.Velocity;

            Assert.True(GetNoteBorderColor(model) == GetPixel(initialFrame, (int)noteTop.X, (int)noteTop.Y), "Note top border is missing before changing velocity.");

            window.MouseDown(start, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(end, RawInputModifiers.Alt | RawInputModifiers.LeftMouseButton);
            using var changingFrame = window.CaptureRenderedFrame()!;

            Assert.True(model.Velocity > initialVelocity, "Velocity is not changed by dragging.");
            Assert.True(GetNoteBorderColor(model) == GetPixel(changingFrame, (int)noteTop.X, (int)noteTop.Y), "Note top border is missing while changing velocity.");

            window.MouseUp(end, MouseButton.Left, RawInputModifiers.Alt);
            using var finalFrame = window.CaptureRenderedFrame()!;

            Assert.True(GetNoteBorderColor(model) == GetPixel(finalFrame, (int)noteTop.X, (int)noteTop.Y), "Note top border is missing after changing velocity.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(5)]
    public Task MovingSelectedNoteToTopRowKeepsDividerAndRemovesExtraBorder(double zoomY) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.ZoomY = zoomY;
            var zoom = owner.ZoomLevelY;
            var model = new NoteViewModel(owner) { Row = 2, X = 100, Width = 100 };
            owner.Notes.Add(model);
            window.Show();
            using var initial = window.CaptureRenderedFrame();
            var note = window.GetVisualDescendants().OfType<NoteControl>().Single();
            var start = note.TranslatePoint(new Point(50, 10), window)!.Value;
            var end = start - new Vector(0, model.Y * zoom);
            var top = end - new Vector(0, 10 * zoom);
            Assert.Equal(GetNoteBorderColor(model), GetPixel(initial!, (int)start.X, (int)(start.Y - 10 * zoom)));
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            using var during = window.CaptureRenderedFrame()!;
            AssertTopRowBorders(during, top, zoom, GetNoteBorderColor(model));
            window.MouseUp(end, MouseButton.Left);
            using var frame = window.CaptureRenderedFrame()!;
            Assert.Equal(0, model.Row);
            Assert.True(model.IsSelected);
            AssertTopRowBorders(frame, top, zoom, GetNoteBorderColor(model));
            window.MouseDown(end, MouseButton.Left);
            window.MouseMove(start, RawInputModifiers.LeftMouseButton);
            using var movedBack = window.CaptureRenderedFrame()!;
            Assert.Equal(GetNoteBorderColor(model), GetPixel(movedBack, (int)start.X, (int)(start.Y - 10 * zoom)));
            window.MouseUp(start, MouseButton.Left);
            Assert.Equal(2, model.Row);
            using var final = window.CaptureRenderedFrame()!;
            Assert.Equal(GetNoteBorderColor(model), GetPixel(final, (int)start.X, (int)(start.Y - 10 * zoom)));
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(0.2)]
    [InlineData(0.5)]
    [InlineData(0.7)]
    [InlineData(0.8)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public Task KeyLabelScalesProportionallyAndStaysCentered(double zoom) => Session.Dispatch(() =>
    {
        var keys = Melanchall.DryWetMidi.Common.SevenBitNumber.Values.Reverse()
            .Select(number => new PianoKeyViewModel(number)).ToArray();
        var keyboard = new PianoKeyboard { Keys = keys, Height = 300 };
        var transform = new ScaleTransform(1, 1);
        var window = new Window
        {
            Width = 100,
            Height = 300 * Math.Max(1, zoom),
            Content = new LayoutTransformControl
            {
                VerticalAlignment = VerticalAlignment.Top,
                LayoutTransform = transform,
                Child = keyboard
            }
        };
        try
        {
            window.Show();
            var key = keys.First(key => key.Label.Length > 0);
            var centerY = key.Y + PianoRollCoordinates.RowHeight / 2;
            var text = new FormattedText(key.Label, CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 12, Brushes.Black);
            using var initial = window.CaptureRenderedFrame()!;
            var originalBounds = GetLabelBounds(initial, centerY);
            transform.ScaleY = zoom;
            keyboard.ZoomLevelY = zoom;
            using var frame = window.CaptureRenderedFrame()!;
            var zoomedBounds = GetLabelBounds(frame, centerY * zoom, zoom);
            var scale = Math.Min(1, PianoRollCoordinates.RowHeight * zoom * 0.98 / text.Height);
            // Bounds are measured in whole pixels, so the expected range is widened to whole pixels too.
            Assert.InRange(zoomedBounds.Width, Math.Floor(originalBounds.Width * scale - 2), Math.Ceiling(originalBounds.Width * scale + 2));
            Assert.InRange(zoomedBounds.Height, Math.Floor(originalBounds.Height * scale - 2), Math.Ceiling(originalBounds.Height * scale + 2));
            Assert.InRange(Math.Abs(zoomedBounds.Center.Y - centerY * zoom), 0, Math.Max(1, scale * 2));
            Assert.True(zoomedBounds.Height < PianoRollCoordinates.RowHeight * zoom);
            Assert.True(zoomedBounds.Top >= (centerY - PianoRollCoordinates.RowHeight / 2) * zoom);
            Assert.True(zoomedBounds.Bottom <= (centerY + PianoRollCoordinates.RowHeight / 2) * zoom);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    private static void AssertTopRowBorders(WriteableBitmap bitmap, Point top, double zoom, Color noteBorderColor)
    {
        var x = (int)top.X;
        var y = (int)top.Y;
        Assert.Equal(Color.Parse("#CCCCCC"), GetPixel(bitmap, x, y - 3));
        Assert.Equal(Color.Parse("#181818"), GetPixel(bitmap, x, y - 2));
        Assert.Equal(Color.Parse("#181818"), GetPixel(bitmap, x, y - 1));
        Assert.NotEqual(Color.Parse("#181818"), GetPixel(bitmap, x, y));
        Assert.Equal(noteBorderColor, GetPixel(bitmap, x, y + (int)(PianoRollCoordinates.RowHeight * zoom) - 1));
    }

    private static Color GetNoteBorderColor(NoteViewModel note)
    {
        var baseColor = Color.Parse(note.IsSelected ? "#FF8208" : "#5295D0");
        return PianoRollColors.GetBorderColor(VelocityToBrushConverter.GetColor(baseColor, note.Velocity));
    }

    private static Rect GetLabelBounds(WriteableBitmap bitmap, double centerY, double zoom = 1)
    {
        var top = (int)Math.Ceiling(centerY - PianoRollCoordinates.RowHeight * zoom);
        var height = (int)Math.Floor(centerY + PianoRollCoordinates.RowHeight * zoom) - top;
        var pixels = Enumerable.Range(top, height)
            .Select(y => (from x in Enumerable.Range(67, 30)
                          let color = GetPixel(bitmap, x, y)
                          where color.R < 220 && color.G < 220 && color.B < 220
                          select new Point(x, y)).ToArray())
            .Where(row => row.Length < 20)
            .SelectMany(row => row).ToArray();
        Assert.NotEmpty(pixels);
        return new Rect(pixels.Min(p => p.X), pixels.Min(p => p.Y),
            pixels.Max(p => p.X) - pixels.Min(p => p.X) + 1,
            pixels.Max(p => p.Y) - pixels.Min(p => p.Y) + 1);
    }

    internal static Color GetPixel(WriteableBitmap bitmap, int x, int y)
    {
        using var buffer = bitmap.Lock();
        var pixel = Marshal.ReadInt32(buffer.Address, y * buffer.RowBytes + x * 4);
        Assert.True(buffer.Format == PixelFormat.Bgra8888 || buffer.Format == PixelFormat.Rgba8888);
        var red = (byte)(pixel >> (buffer.Format == PixelFormat.Bgra8888 ? 16 : 0));
        var blue = (byte)(pixel >> (buffer.Format == PixelFormat.Bgra8888 ? 0 : 16));
        return Color.FromArgb((byte)(pixel >> 24), red, (byte)(pixel >> 8), blue);
    }
}
