using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class NoteVelocityTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(NoteVelocityTests).Assembly);

    private static readonly Color BlueColor = Color.Parse("#5295D0");
    private static readonly Color OrangeColor = Color.Parse("#FF8208");

    [Fact]
    public void VelocityChangesOnlySaturationOfBaseColor()
    {
        foreach (var baseColor in new[] { BlueColor, OrangeColor })
        {
            var baseHslColor = baseColor.ToHsl();
            var previousSaturation = -1.0;

            foreach (var velocity in SevenBitNumber.Values)
            {
                var hslColor = VelocityToBrushConverter.GetColor(baseColor, velocity).ToHsl();

                Assert.InRange(Math.Abs(hslColor.H - baseHslColor.H), 0, 2);
                Assert.InRange(Math.Abs(hslColor.L - baseHslColor.L), 0, 0.01);
                Assert.True(hslColor.S >= previousSaturation - 0.005, $"Saturation must not decrease with velocity ({velocity}).");
                previousSaturation = hslColor.S;
            }

            var minVelocityColor = VelocityToBrushConverter.GetColor(baseColor, SevenBitNumber.MinValue).ToHsl();
            var maxVelocityColor = VelocityToBrushConverter.GetColor(baseColor, SevenBitNumber.MaxValue).ToHsl();

            Assert.InRange(minVelocityColor.S, 0.3, 0.6);
            Assert.InRange(maxVelocityColor.S, 0.99, 1);
        }
    }

    [Theory]
    [InlineData(-20, 113)]
    [InlineData(30, 80)]
    [InlineData(-200, 127)]
    [InlineData(300, 0)]
    public Task AltDragChangesVelocityAndShowsSlider(double offsetY, int expectedVelocity) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var note = AddNote(owner, 100, 10);
            var otherNote = AddNote(owner, 300, 10);
            owner.NotesSelectionManager.SelectSingleNote(otherNote);
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var start = canvas.TranslatePoint(new Point(150, note.Y + 10), window)!.Value;
            var end = start + new Vector(0, offsetY);

            window.MouseDown(start, MouseButton.Left, RawInputModifiers.Alt);

            var editor = Assert.Single(window.GetVisualDescendants().OfType<VelocityEditor>());
            Assert.Equal("100", editor.VelocityText);
            AssertThumbIsUnderPoint(window, editor, (SevenBitNumber)100, start);

            window.MouseMove(end, RawInputModifiers.Alt | RawInputModifiers.LeftMouseButton);

            Assert.Equal((SevenBitNumber)expectedVelocity, note.Velocity);
            Assert.Equal((SevenBitNumber)100, note.InteractionNote.Velocity);
            Assert.Equal(expectedVelocity.ToString(), editor.VelocityText);
            if (expectedVelocity is > 0 and < 127)
                AssertThumbIsUnderPoint(window, editor, (SevenBitNumber)expectedVelocity, end);

            window.MouseUp(end, MouseButton.Left, RawInputModifiers.Alt);

            Assert.Empty(window.GetVisualDescendants().OfType<VelocityEditor>());
            Assert.Equal((SevenBitNumber)expectedVelocity, note.Velocity);
            Assert.Equal((SevenBitNumber)expectedVelocity, note.InteractionNote.Velocity);
            Assert.Equal((SevenBitNumber)100, otherNote.Velocity);
            Assert.Same(otherNote, Assert.Single(owner.NotesSelectionManager.SelectedNotes));
            Assert.Equal(100, note.X);
            Assert.Equal(10, note.Row);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task EscapeCancelsVelocityChanging() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var note = AddNote(owner, 100, 10);
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var start = canvas.TranslatePoint(new Point(150, note.Y + 10), window)!.Value;
            var end = start - new Vector(0, 15);

            window.MouseDown(start, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(end, RawInputModifiers.Alt | RawInputModifiers.LeftMouseButton);
            Assert.Equal((SevenBitNumber)110, note.Velocity);

            window.KeyPress(Key.Escape, RawInputModifiers.Alt, PhysicalKey.Escape, null);
            window.MouseUp(end, MouseButton.Left, RawInputModifiers.Alt);

            Assert.Empty(window.GetVisualDescendants().OfType<VelocityEditor>());
            Assert.Equal((SevenBitNumber)100, note.Velocity);
            Assert.Equal((SevenBitNumber)100, note.InteractionNote.Velocity);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task NoteColorFollowsVelocityAndSelection() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var note = AddNote(owner, 100, 10);
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var noteControl = window.GetVisualDescendants().OfType<NoteControl>().Single();
            Assert.Equal(VelocityToBrushConverter.GetColor(BlueColor, (SevenBitNumber)100), ((ISolidColorBrush)noteControl.Fill!).Color);
            Assert.Equal(VelocityToBrushConverter.GetColor(OrangeColor, (SevenBitNumber)100), ((ISolidColorBrush)noteControl.SelectedFill!).Color);

            owner.ChangeNote(note, n =>
            {
                n.Velocity = (SevenBitNumber)30;
                return true;
            });

            Assert.Equal(VelocityToBrushConverter.GetColor(BlueColor, (SevenBitNumber)30), ((ISolidColorBrush)noteControl.Fill!).Color);
            Assert.Equal(VelocityToBrushConverter.GetColor(OrangeColor, (SevenBitNumber)30), ((ISolidColorBrush)noteControl.SelectedFill!).Color);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    private static NoteViewModel AddNote(MainWindowViewModel owner, long time, int row)
    {
        var note = owner.CreateNoteViewModel(new Note((SevenBitNumber)(PianoRollCoordinates.TotalRows - 1 - row), 100, time)
        {
            Velocity = (SevenBitNumber)100,
        });
        owner.Notes.Add(note);
        return note;
    }

    private static void AssertThumbIsUnderPoint(Window window, VelocityEditor editor, SevenBitNumber velocity, Point point)
    {
        var thumbCenter = editor.TranslatePoint(
            new Point(VelocityEditor.ThumbCenterX, VelocityEditor.GetThumbCenterY(velocity)),
            window)!.Value;

        Assert.InRange(Math.Abs(thumbCenter.X - point.X), 0, 0.5);
        Assert.InRange(Math.Abs(thumbCenter.Y - point.Y), 0, VelocityEditor.PixelsPerVelocityStep);
    }
}
