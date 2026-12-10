using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Interaction;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class SelectionTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(SelectionTests).Assembly);

    [Fact]
    public Task CtrlClickTogglesNotesWithoutMovingOrResizing() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var first = AddNote(owner, 100, 2);
            var second = AddNote(owner, 300, 3);
            window.Show();
            using var frame = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            Click(window, canvas, new Point(150, first.Y + 10));
            Click(window, canvas, new Point(301, second.Y + 10), RawInputModifiers.Control);
            Assert.Equal(new[] { first, second }, owner.NotesSelectionManager.SelectedNotes);
            Assert.False(owner.NotesSelectionManager.IsSingleNoteSelected);
            Assert.Null(owner.NotesSelectionManager.SelectedNote);
            Assert.True(first.IsSelected);
            Assert.True(second.IsSelected);

            Click(window, canvas, new Point(399, second.Y + 10), RawInputModifiers.Control);
            Assert.Same(first, Assert.Single(owner.NotesSelectionManager.SelectedNotes));
            Assert.False(second.IsSelected);
            Assert.True(owner.NotesSelectionManager.IsSingleNoteSelected);
            Assert.Same(first, owner.NotesSelectionManager.SelectedNote);
            Assert.Equal(300, second.X);
            Assert.Equal(100, second.Width);
            Assert.Equal(3, second.Row);

            Click(window, canvas, new Point(350, second.Y + 10));
            Assert.Same(second, Assert.Single(owner.NotesSelectionManager.SelectedNotes));
            Assert.False(first.IsSelected);
            Click(window, canvas, new Point(350, second.Y + 10), RawInputModifiers.Control);
            Assert.False(owner.NotesSelectionManager.HasSelectedNotes);
            Assert.False(second.IsSelected);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(true, -2)]
    [InlineData(false, 2)]
    public Task CtrlRectangleAddsContainedAndIntersectingNotes(bool reverse, double zoom) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.ZoomX = owner.ZoomY = zoom;
            var contained = AddNote(owner, 100, 2);
            var intersecting = AddNote(owner, 300, 3);
            var outside = AddNote(owner, 500, 2);
            var previous = AddNote(owner, 600, 4);
            owner.NotesSelectionManager.SelectSingleNote(previous);
            window.Show();
            using var initial = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var topLeft = new Point(80, contained.Y - 5);
            var bottomRight = new Point(350, intersecting.Y + PianoRollCoordinates.RowHeight + 5);
            var start = ToWindow(window, canvas, reverse ? bottomRight : topLeft);
            var end = ToWindow(window, canvas, reverse ? topLeft : bottomRight);
            window.MouseDown(start, MouseButton.Left, RawInputModifiers.Control);
            window.MouseMove(end, RawInputModifiers.Control | RawInputModifiers.LeftMouseButton);
            Assert.True(window.FindControl<Border>("SelectionPreview")!.IsVisible);
            Assert.True(contained.IsSelected);
            Assert.True(intersecting.IsSelected);
            Assert.True(previous.IsSelected);
            Assert.False(outside.IsSelected);
            window.MouseUp(end, MouseButton.Left, RawInputModifiers.Control);
            Assert.False(window.FindControl<Border>("SelectionPreview")!.IsVisible);
            Assert.Equal(3, owner.NotesSelectionManager.SelectionCount);
            Assert.Equal(4, owner.Notes.NotesForUi.Count);

            window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            Assert.Same(outside, Assert.Single(owner.Notes.NotesForUi));
            Assert.False(owner.NotesSelectionManager.HasSelectedNotes);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task EscapeCancelsRectangleAndOrdinaryDragStillDraws() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var target = AddNote(owner, 100, 2);
            var previous = AddNote(owner, 500, 4);
            owner.NotesSelectionManager.SelectSingleNote(previous);
            window.Show();
            using var initial = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var start = ToWindow(window, canvas, new Point(80, target.Y - 5));
            var end = ToWindow(window, canvas, new Point(250, target.Y + 25));
            window.MouseDown(start, MouseButton.Left, RawInputModifiers.Control);
            window.MouseMove(end, RawInputModifiers.Control | RawInputModifiers.LeftMouseButton);
            Assert.True(target.IsSelected);
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            window.MouseUp(end, MouseButton.Left);
            Assert.Same(previous, Assert.Single(owner.NotesSelectionManager.SelectedNotes));
            Assert.False(target.IsSelected);
            Assert.False(window.FindControl<Border>("SelectionPreview")!.IsVisible);

            start = ToWindow(window, canvas, new Point(100, target.Y + 100));
            end = ToWindow(window, canvas, new Point(250, target.Y + 100));
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            window.MouseUp(end, MouseButton.Left);
            Assert.Equal(3, owner.Notes.NotesForUi.Count);
            Assert.False(owner.NotesSelectionManager.HasSelectedNotes);
            var drawn = owner.Notes.NotesForUi.Last();
            Assert.Equal(100, drawn.X);
            Assert.Equal(150, drawn.Width);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(false, false, 0, 143)]
    [InlineData(true, false, 2, 100)]
    [InlineData(true, true, -2, 143)]
    public Task DragMovesSelectedNotesTogether(bool snap, bool shift, double zoom, double expectedDelta) =>
        Session.Dispatch(() =>
        {
            var window = new MainWindow { Width = 1400, Height = 900 };
            try
            {
                var owner = (MainWindowViewModel)window.DataContext!;
                owner.ZoomX = owner.ZoomY = zoom;
                owner.IsSnappingEnabled = snap;
                owner.GridStepSize = new MidiTimeSpan(100);
                var first = AddNote(owner, 100, 2);
                var second = AddNote(owner, 260, 4);
                var unselected = AddNote(owner, 500, 3);
                owner.NotesSelectionManager.SelectNotes(new[] { first, second });
                window.Show();
                using var frame = window.CaptureRenderedFrame();
                var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
                var secondControl = window.GetVisualDescendants().OfType<NoteControl>()
                    .Single(c => ReferenceEquals(c.DataContext, second));
                var start = ToWindow(window, canvas, new Point(150, first.Y + 10));
                var end = ToWindow(window, canvas, new Point(293, first.Y + 50));
                var modifiers = shift ? RawInputModifiers.Shift : RawInputModifiers.None;
                window.MouseDown(start, MouseButton.Left, modifiers);
                window.MouseMove(end, modifiers | RawInputModifiers.LeftMouseButton);
                var transform = Assert.IsType<TranslateTransform>(secondControl.RenderTransform);
                Assert.Equal(expectedDelta, transform.X, 6);
                Assert.Equal(40, transform.Y, 6);
                Assert.Equal(260, second.X);
                window.MouseUp(end, MouseButton.Left, modifiers);
                Assert.Equal(100 + expectedDelta, first.X);
                Assert.Equal(260 + expectedDelta, second.X);
                Assert.Equal(4, first.Row);
                Assert.Equal(6, second.Row);
                Assert.Equal(100, first.Width);
                Assert.Equal(100, second.Width);
                Assert.Equal((long)(260 + expectedDelta), second.InteractionNote.Time);
                Assert.Equal(100, second.InteractionNote.Length);
                Assert.Equal(500, unselected.X);
                Assert.Equal(2, owner.NotesSelectionManager.SelectionCount);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    [Fact]
    public Task GroupMovementRespectsEarliestNoteAndRowBounds() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.IsSnappingEnabled = true;
            owner.GridStepSize = new MidiTimeSpan(100);
            var first = AddNote(owner, 130, 0);
            var anchor = AddNote(owner, 300, 2);
            var last = AddNote(owner, 500, PianoRollCoordinates.TotalRows - 1);
            owner.NotesSelectionManager.SelectNotes(new[] { first, anchor, last });
            window.Show();
            using var frame = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var start = ToWindow(window, canvas, new Point(350, anchor.Y + 10));
            var end = ToWindow(window, canvas, new Point(100, anchor.Y - 30));
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            window.MouseUp(end, MouseButton.Left);
            Assert.Equal(30, first.X);
            Assert.Equal(200, anchor.X);
            Assert.Equal(400, last.X);
            Assert.Equal(0, first.Row);
            Assert.Equal(2, anchor.Row);
            Assert.Equal(PianoRollCoordinates.TotalRows - 1, last.Row);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task GroupMovementDoesNotCrossTimelineBoundsOrReverseDirection(bool rightEdge) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.IsSnappingEnabled = true;
            owner.GridStepSize = new MidiTimeSpan(100);
            var anchor = AddNote(owner, rightEdge ? 100 : 130, 2);
            var other = AddNote(owner, rightEdge ? owner.ProjectWidth - 200 : 0, 4);
            owner.NotesSelectionManager.SelectNotes(new[] { anchor, other });
            window.Show();
            using var frame = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var start = ToWindow(window, canvas, new Point(anchor.X + 50, anchor.Y + 10));
            var end = ToWindow(window, canvas, new Point(anchor.X + (rightEdge ? 350 : -50), anchor.Y + 10));
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            window.MouseUp(end, MouseButton.Left);
            Assert.Equal(rightEdge ? 200 : 130, anchor.X);
            Assert.Equal(rightEdge ? owner.ProjectWidth - 100 : 0, other.X);
            Assert.Equal(2, owner.NotesSelectionManager.SelectionCount);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task GroupDragCanBeCancelledAndDeleteRemovesSelection() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var first = AddNote(owner, 100, 2);
            var second = AddNote(owner, 300, 3);
            var other = AddNote(owner, 500, 4);
            owner.NotesSelectionManager.SelectNotes(new[] { first, second });
            window.Show();
            using var frame = window.CaptureRenderedFrame();
            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var control = window.GetVisualDescendants().OfType<NoteControl>()
                .Single(c => ReferenceEquals(c.DataContext, second));
            var originalTransform = control.RenderTransform;
            var start = ToWindow(window, canvas, new Point(150, first.Y + 10));
            var end = ToWindow(window, canvas, new Point(200, first.Y + 30));
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            window.MouseUp(end, MouseButton.Left);
            Assert.Equal(100, first.X);
            Assert.Equal(300, second.X);
            Assert.Same(originalTransform, control.RenderTransform);
            Assert.Equal(2, owner.NotesSelectionManager.SelectionCount);

            window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            Assert.Same(other, Assert.Single(owner.Notes.NotesForUi));
            Assert.Same(other.InteractionNote, Assert.Single(owner.MediaCenter.NotesForPlayback.OfType<Note>()));
            Assert.False(owner.NotesSelectionManager.HasSelectedNotes);
            Assert.False(first.IsSelected);
            Assert.False(second.IsSelected);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ResizingSelectedNoteEdgeResizesAllSelectedNotes(bool isLeftEdge) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.IsSnappingEnabled = false;
            var first = AddNote(owner, 100, 2);
            var second = AddNote(owner, 300, 4);
            var unselected = AddNote(owner, 500, 3);
            owner.NotesSelectionManager.SelectNotes(new[] { first, second });
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var secondControl = window.GetVisualDescendants().OfType<NoteControl>()
                .Single(c => ReferenceEquals(c.DataContext, second));
            var edgeX = isLeftEdge ? first.X + 2 : first.X + first.Width - 2;
            var delta = isLeftEdge ? -30 : 40;
            var start = ToWindow(window, canvas, new Point(edgeX, first.Y + 10));
            var end = ToWindow(window, canvas, new Point(edgeX + delta, first.Y + 10));
            var expectedLeftDelta = isLeftEdge ? delta : 0;
            var expectedWidth = isLeftEdge ? 100 - delta : 100 + delta;

            window.MouseDown(start, MouseButton.Left);

            Assert.True(first.IsSelected, "Resized note is not selected.");
            Assert.True(second.IsSelected, "Other selected note is deselected when resizing starts.");

            window.MouseMove(end, RawInputModifiers.LeftMouseButton);

            var transform = Assert.IsType<TranslateTransform>(secondControl.RenderTransform);
            Assert.Equal(expectedLeftDelta, transform.X, 6);
            Assert.Equal(0, transform.Y, 6);
            Assert.Equal(expectedWidth, secondControl.Width, 6);
            Assert.Equal(300, second.X);

            window.MouseUp(end, MouseButton.Left);

            Assert.Equal(100 + expectedLeftDelta, first.X);
            Assert.Equal(300 + expectedLeftDelta, second.X);
            Assert.Equal(expectedWidth, first.Width);
            Assert.Equal(expectedWidth, second.Width);
            Assert.Equal(expectedWidth, secondControl.Width, 6);
            Assert.Equal(2, first.Row);
            Assert.Equal(4, second.Row);
            Assert.Equal((long)(300 + expectedLeftDelta), second.InteractionNote.Time);
            Assert.Equal((long)expectedWidth, second.InteractionNote.Length);
            Assert.Equal(500, unselected.X);
            Assert.Equal(100, unselected.Width);
            Assert.Equal(2, owner.NotesSelectionManager.SelectionCount);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task GroupResizingDoesNotMoveNotesBeforeTimelineStart() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            owner.IsSnappingEnabled = false;
            var first = AddNote(owner, 20, 2);
            var anchor = AddNote(owner, 300, 4);
            owner.NotesSelectionManager.SelectNotes(new[] { first, anchor });
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var start = ToWindow(window, canvas, new Point(anchor.X + 2, anchor.Y + 10));
            var end = ToWindow(window, canvas, new Point(anchor.X - 48, anchor.Y + 10));

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            window.MouseUp(end, MouseButton.Left);

            Assert.Equal(20, first.X);
            Assert.Equal(100, first.Width);
            Assert.Equal(300, anchor.X);
            Assert.Equal(100, anchor.Width);
            Assert.Equal(2, owner.NotesSelectionManager.SelectionCount);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task ClickingSelectedNoteEdgeWithoutDraggingSelectsOnlyThatNote() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var first = AddNote(owner, 100, 2);
            var second = AddNote(owner, 300, 4);
            owner.NotesSelectionManager.SelectNotes(new[] { first, second });
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;

            Click(window, canvas, new Point(first.X + first.Width - 2, first.Y + 10));

            Assert.Same(first, Assert.Single(owner.NotesSelectionManager.SelectedNotes));
            Assert.Equal(100, first.Width);
            Assert.Equal(100, second.Width);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public Task ProcessingUsesSelectionOrAllNotes(bool asynchronous, bool merge, bool selectNotes) =>
        Session.Dispatch(async () =>
        {
            using var owner = new MainWindowViewModel(1400);
            var first = AddNote(owner, 100, 2);
            var second = AddNote(owner, 200, 2);
            var unselected = AddNote(owner, 300, 2);
            var originalMidi = unselected.InteractionNote;
            if (selectNotes)
                owner.NotesSelectionManager.SelectNotes(new[] { first, second });
            var operation = new ProcessDataWindowResult
            {
                IsMergeSelected = merge,
                IsSplitSelected = !merge,
                IsSplitByPartsNumberSelected = !merge,
                PartsNumber = 2,
                LengthType = TimeSpanType.Midi
            };
            if (asynchronous)
                await owner.ProcessDataAsync(operation);
            else
                owner.ProcessData(operation);

            var expectedCount = merge ? (selectNotes ? 2 : 1) : (selectNotes ? 5 : 6);
            Assert.Equal(expectedCount, owner.Notes.NotesForUi.Count);
            var playbackNotes = owner.MediaCenter.NotesForPlayback.OfType<Note>().ToArray();
            Assert.Equal(expectedCount, playbackNotes.Length);
            Assert.All(owner.Notes.NotesForUi, note => Assert.Contains(note.InteractionNote, playbackNotes));
            Assert.DoesNotContain(first, owner.Notes.NotesForUi);
            Assert.DoesNotContain(second, owner.Notes.NotesForUi);
            if (selectNotes)
            {
                Assert.Contains(unselected, owner.Notes.NotesForUi);
                Assert.Same(originalMidi, unselected.InteractionNote);
                Assert.Equal(300, originalMidi.Time);
                Assert.Equal(100, originalMidi.Length);
                Assert.False(unselected.IsSelected);
                Assert.Equal(expectedCount - 1, owner.NotesSelectionManager.SelectionCount);
                Assert.All(owner.NotesSelectionManager.SelectedNotes, note => Assert.True(note.IsSelected));
                Assert.DoesNotContain(first, owner.NotesSelectionManager.SelectedNotes);
            }
            else
                Assert.False(owner.NotesSelectionManager.HasSelectedNotes);
            if (merge)
                Assert.Equal(selectNotes ? 200 : 300,
                    owner.Notes.NotesForUi.Single(n => n.X == 100).Width);
            else
                Assert.All(owner.Notes.NotesForUi.Where(n => n != unselected), note => Assert.Equal(50, note.Width));

            return true;
        }, CancellationToken.None);

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task QuantizingUsesSelectionOrAllNotes(bool asynchronous, bool selectNotes) =>
        Session.Dispatch(async () =>
        {
            using var owner = new MainWindowViewModel(1400);
            owner.GridStepSize = new MidiTimeSpan(100);
            var first = AddNote(owner, 130, 2);
            var second = AddNote(owner, 330, 3);
            var secondTime = second.InteractionNote.Time;
            if (selectNotes)
                owner.NotesSelectionManager.SelectSingleNote(first);

            var operation = new ProcessDataWindowResult { IsQuantizeSelected = true };
            if (asynchronous)
                await owner.ProcessDataAsync(operation);
            else
                owner.ProcessData(operation);

            Assert.Equal(2, owner.Notes.NotesForUi.Count);
            Assert.DoesNotContain(first, owner.Notes.NotesForUi);
            if (selectNotes)
            {
                Assert.Contains(second, owner.Notes.NotesForUi);
                Assert.Equal(secondTime, second.InteractionNote.Time);
                Assert.Single(owner.NotesSelectionManager.SelectedNotes);
            }
            else
            {
                Assert.DoesNotContain(second, owner.Notes.NotesForUi);
                Assert.False(owner.NotesSelectionManager.HasSelectedNotes);
            }
            Assert.All(owner.Notes.NotesForUi.Where(n => n != second),
                note => Assert.Equal(0, note.InteractionNote.Time % 100));

            return true;
        }, CancellationToken.None);

    private static NoteViewModel AddNote(MainWindowViewModel owner, double x, int row)
    {
        var note = new NoteViewModel(owner) { X = x, Row = row, Width = 100 };
        owner.Notes.Add(note);
        return note;
    }

    private static Point ToWindow(Window window, Canvas canvas, Point point) =>
        canvas.TranslatePoint(point, window)!.Value;

    private static void Click(Window window, Canvas canvas, Point point,
        RawInputModifiers modifiers = RawInputModifiers.None)
    {
        var position = ToWindow(window, canvas, point);
        window.MouseDown(position, MouseButton.Left, modifiers);
        window.MouseUp(position, MouseButton.Left, modifiers);
    }
}
