using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Melanchall.DryWetMidi.Common;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class PianoKeyboardTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(PianoKeyboardTests).Assembly);

    [Theory]
    [InlineData(127, 0.9)] // G9, white key
    [InlineData(126, 0.3)] // F#9, black key
    [InlineData(125, 0.9)] // F9, white key next to the black one
    public Task PressingKeyRaisesPressedAndReleasedEvents(int noteNumber, double keyWidthRatio) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var events = new List<string>();
            window.Show();

            var keyboard = window.FindControl<PianoKeyboard>("PianoKeysItemsControl")!;
            keyboard.KeyPressed += (_, e) => events.Add($"On {e.NoteNumber}");
            keyboard.KeyReleased += (_, e) => events.Add($"Off {e.NoteNumber}");

            var keyY = (PianoRollCoordinates.TotalRows - 1 - noteNumber) * PianoRollCoordinates.RowHeight;
            var point = keyboard.TranslatePoint(
                new Point(keyboard.Bounds.Width * keyWidthRatio, keyY + PianoRollCoordinates.RowHeight / 2),
                window)!.Value;

            window.MouseDown(point, MouseButton.Left);

            Assert.Equal(new[] { $"On {noteNumber}" }, events);
            Assert.Equal((SevenBitNumber)noteNumber, keyboard.PressedNoteNumber);

            window.MouseMove(point + new Vector(0, 100), RawInputModifiers.LeftMouseButton);
            window.MouseUp(point + new Vector(0, 100), MouseButton.Left);

            Assert.Equal(new[] { $"On {noteNumber}", $"Off {noteNumber}" }, events);
            Assert.Null(keyboard.PressedNoteNumber);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(125, 0.9)] // F9, white key
    [InlineData(126, 0.3)] // F#9, black key
    public Task PressedKeyIsBlueWithDarkerBlueBorder(int noteNumber, double keyWidthRatio) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();

            var keyboard = window.FindControl<PianoKeyboard>("PianoKeysItemsControl")!;
            var keyY = (PianoRollCoordinates.TotalRows - 1 - noteNumber) * PianoRollCoordinates.RowHeight;
            var keyCenter = keyboard.TranslatePoint(
                new Point(keyboard.Bounds.Width * keyWidthRatio, keyY + PianoRollCoordinates.RowHeight / 2),
                window)!.Value;

            window.MouseDown(keyCenter, MouseButton.Left);
            using var frame = window.CaptureRenderedFrame()!;
            window.MouseUp(keyCenter, MouseButton.Left);

            var x = (int)keyCenter.X;
            var centerY = (int)keyCenter.Y;

            Assert.True(
                PianoRollColors.DryWetMidiBlueColor == RenderingTests.GetPixel(frame, x, centerY),
                "Pressed key is not filled with the DryWetMIDI blue color.");

            foreach (var direction in new[] { -1, 1 })
            {
                var edgeColor = GetFirstPixelOfOtherColor(frame, x, centerY, direction, PianoRollColors.DryWetMidiBlueColor);
                AssertDarkerShade(edgeColor, PianoRollColors.DryWetMidiBlueColor, $"Border of the pressed key (direction {direction}) is not a darker blue: {edgeColor}.");
            }
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task NaturalKeysAndLanesUseNaturalKeyColor() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();

            var keyboard = window.FindControl<PianoKeyboard>("PianoKeysItemsControl")!;
            var naturalKeyY = PianoRollCoordinates.RowHeight / 2; // G9
            var keyPoint = keyboard.TranslatePoint(new Point(keyboard.Bounds.Width * 0.9, naturalKeyY), window)!.Value;
            var lanePoint = keyboard.TranslatePoint(new Point(keyboard.Bounds.Width + 200, naturalKeyY), window)!.Value;

            using var frame = window.CaptureRenderedFrame()!;

            Assert.True(
                PianoRollColors.NaturalKeyColor == RenderingTests.GetPixel(frame, (int)keyPoint.X, (int)keyPoint.Y),
                "Natural key is not filled with the natural key color.");
            Assert.True(
                PianoRollColors.NaturalKeyColor == RenderingTests.GetPixel(frame, (int)lanePoint.X, (int)lanePoint.Y),
                "Natural key lane is not filled with the natural key color.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task SharpKeyLanesUseLightBlueColor() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();

            var keyboard = window.FindControl<PianoKeyboard>("PianoKeysItemsControl")!;
            var sharpKeyY = PianoRollCoordinates.RowHeight * 1.5; // F#9
            var lanePoint = keyboard.TranslatePoint(new Point(keyboard.Bounds.Width + 200, sharpKeyY), window)!.Value;

            using var frame = window.CaptureRenderedFrame()!;

            var laneColor = RenderingTests.GetPixel(frame, (int)lanePoint.X, (int)lanePoint.Y);
            Assert.True(
                PianoRollColors.SharpKeyRowColor == laneColor,
                $"Sharp key lane is not filled with the sharp key lane color: {laneColor}.");

            var laneHslColor = laneColor.ToHsl();
            var dryWetMidiBlueHslColor = PianoRollColors.DryWetMidiBlueColor.ToHsl();
            Assert.True(
                Math.Abs(laneHslColor.H - dryWetMidiBlueHslColor.H) < 2 && laneHslColor.L > dryWetMidiBlueHslColor.L,
                $"Sharp key lane color is not a light shade of the DryWetMIDI blue: {laneColor}.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task PressingKeyWithoutOutputEndpointKeepsEditorWorking() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.MediaCenter.SelectedOutputEndpoint = null;
            window.Show();

            var keyboard = window.FindControl<PianoKeyboard>("PianoKeysItemsControl")!;
            var point = keyboard.TranslatePoint(new Point(keyboard.Bounds.Width * 0.9, PianoRollCoordinates.RowHeight / 2), window)!.Value;

            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);

            Assert.Null(owner.MediaCenter.MidiOperationError);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    private static Color GetFirstPixelOfOtherColor(WriteableBitmap bitmap, int x, int y, int direction, Color color)
    {
        var currentY = y;

        while (RenderingTests.GetPixel(bitmap, x, currentY) == color)
        {
            currentY += direction;
        }

        return RenderingTests.GetPixel(bitmap, x, currentY);
    }

    private static void AssertDarkerShade(Color actualColor, Color baseColor, string message)
    {
        var actualHslColor = actualColor.ToHsl();
        var baseHslColor = baseColor.ToHsl();

        Assert.True(Math.Abs(actualHslColor.H - baseHslColor.H) <= 5, message);
        Assert.True(Math.Abs(actualHslColor.S - baseHslColor.S) <= 0.1, message);
        Assert.True(actualHslColor.L < baseHslColor.L - 0.03, message);
    }
}
