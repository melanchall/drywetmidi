using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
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
}
