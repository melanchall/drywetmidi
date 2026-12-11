using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.PianoRoll.Models;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class UndoRedoTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UndoRedoTests).Assembly);

    [Fact]
    public Task ToolbarButtonsUndoAndRedoDrawnNote() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var undoButton = window.FindControl<Button>("UndoButton")!;
            var redoButton = window.FindControl<Button>("RedoButton")!;
            var isMacOS = OperatingSystem.IsMacOS();

            Assert.False(undoButton.IsEffectivelyEnabled, "Undo button must be disabled when there is nothing to undo.");
            Assert.False(redoButton.IsEffectivelyEnabled, "Redo button must be disabled when there is nothing to redo.");
            Assert.Equal($"Undo the last notes edit ({PianoRollHelpContent.GetUndoShortcut(isMacOS)}).", ToolTip.GetTip(undoButton));
            Assert.Equal($"Redo the last undone notes edit ({PianoRollHelpContent.GetRedoShortcut(isMacOS)}).", ToolTip.GetTip(redoButton));

            var start = ToWindow(window, canvas, new Point(100, 2 * PianoRollCoordinates.RowHeight + 10));
            var end = ToWindow(window, canvas, new Point(300, 2 * PianoRollCoordinates.RowHeight + 10));
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            window.MouseUp(end, MouseButton.Left);

            var note = Assert.Single(owner.Notes.NotesForUi);
            var drawnState = NoteState.FromNote(note.InteractionNote);
            Assert.True(undoButton.IsEffectivelyEnabled, "Undo button must be enabled after a note is drawn.");

            ClickButton(window, undoButton);

            Assert.Empty(owner.Notes.NotesForUi);
            Assert.Empty(owner.MediaCenter.NotesForPlayback.OfType<Note>());
            Assert.False(undoButton.IsEffectivelyEnabled, "Undo button must be disabled after the only edit is undone.");
            Assert.True(redoButton.IsEffectivelyEnabled, "Redo button must be enabled after an edit is undone.");

            ClickButton(window, redoButton);

            Assert.Same(note, Assert.Single(owner.Notes.NotesForUi));
            Assert.Same(note.InteractionNote, Assert.Single(owner.MediaCenter.NotesForPlayback.OfType<Note>()));
            Assert.Equal(drawnState, NoteState.FromNote(note.InteractionNote));
            Assert.True(undoButton.IsEffectivelyEnabled, "Undo button must be enabled after an edit is redone.");
            Assert.False(redoButton.IsEffectivelyEnabled, "Redo button must be disabled after the only edit is redone.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task DeletedNotesAreRestoredAsOneStepByHotkeys() => Session.Dispatch(() =>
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
            canvas.Focus();
            window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            Assert.Same(other, Assert.Single(owner.Notes.NotesForUi));

            window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z");

            Assert.Equal(new[] { first, second, other }.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());
            Assert.Equal(
                new[] { first, second, other }.Select(n => n.InteractionNote).ToHashSet(),
                owner.MediaCenter.NotesForPlayback.OfType<Note>().ToHashSet());
            Assert.Equal(300, second.X);
            Assert.Equal(3, second.Row);

            window.KeyPress(Key.Y, RawInputModifiers.Control, PhysicalKey.Y, "y");

            Assert.Same(other, Assert.Single(owner.Notes.NotesForUi));
            Assert.Same(other.InteractionNote, Assert.Single(owner.MediaCenter.NotesForPlayback.OfType<Note>()));

            window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z");
            window.KeyPress(Key.Z, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.Z, "Z");

            Assert.Same(other, Assert.Single(owner.Notes.NotesForUi));
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task MovingSelectedNotesIsUndoneAsOneStep() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var first = AddNote(owner, 100, 2);
            var second = AddNote(owner, 260, 4);
            var firstState = NoteState.FromNote(first.InteractionNote);
            var secondState = NoteState.FromNote(second.InteractionNote);
            owner.NotesSelectionManager.SelectNotes(new[] { first, second });
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            Drag(window, canvas, new Point(150, first.Y + 10), new Point(250, first.Y + 50));
            var firstMovedState = NoteState.FromNote(first.InteractionNote);
            var secondMovedState = NoteState.FromNote(second.InteractionNote);

            Assert.Equal(200, first.X);
            Assert.Equal(6, second.Row);
            Assert.Equal(1, owner.NotesEditHistory.UndoEditsCount);

            owner.Undo();

            Assert.Equal(firstState, NoteState.FromNote(first.InteractionNote));
            Assert.Equal(secondState, NoteState.FromNote(second.InteractionNote));
            Assert.Equal(100, first.X);
            Assert.Equal(2, first.Row);
            Assert.Equal(260, second.X);
            Assert.Equal(4, second.Row);
            Assert.False(owner.CanUndo, "Moving the notes must be a single edit.");

            owner.Redo();

            Assert.Equal(firstMovedState, NoteState.FromNote(first.InteractionNote));
            Assert.Equal(secondMovedState, NoteState.FromNote(second.InteractionNote));
            Assert.Equal(200, first.X);
            Assert.Equal(6, second.Row);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task ResizingNoteIsUndone() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var note = AddNote(owner, 100, 2);
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            Drag(window, canvas, new Point(199, note.Y + 10), new Point(299, note.Y + 10));
            Assert.Equal(200, note.Width);

            owner.Undo();

            Assert.Equal(100, note.Width);
            Assert.Equal(100, note.InteractionNote.Length);
            Assert.Equal(100, note.InteractionNote.Time);

            owner.Redo();

            Assert.Equal(200, note.Width);
            Assert.Equal(200, note.InteractionNote.Length);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task VelocityChangeIsUndone() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var note = AddNote(owner, 100, 2);
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            Drag(window, canvas, new Point(150, note.Y + 10), new Point(150, note.Y - 20), RawInputModifiers.Alt);
            Assert.Equal((SevenBitNumber)120, note.InteractionNote.Velocity);

            owner.Undo();

            Assert.Equal((SevenBitNumber)100, note.Velocity);
            Assert.Equal((SevenBitNumber)100, note.InteractionNote.Velocity);

            owner.Redo();

            Assert.Equal((SevenBitNumber)120, note.Velocity);
            Assert.Equal((SevenBitNumber)120, note.InteractionNote.Velocity);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task UndoHotkeyIsIgnoredWhileNoteIsDragged() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var note = AddNote(owner, 100, 2);
            owner.ChangeNote(note, n =>
            {
                n.Velocity = (SevenBitNumber)50;
                return true;
            });
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var start = ToWindow(window, canvas, new Point(150, note.Y + 10));
            var end = ToWindow(window, canvas, new Point(250, note.Y + 10));
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);

            Assert.True(canvas.Focus(), "Canvas must be able to receive focus during the drag.");
            Assert.Same(canvas, window.FocusManager?.GetFocusedElement());

            window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z");
            window.MouseUp(end, MouseButton.Left);

            Assert.Equal((SevenBitNumber)50, note.InteractionNote.Velocity);
            Assert.Equal(200, note.X);
            Assert.Equal(2, owner.NotesEditHistory.UndoEditsCount);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(Key.Space, PhysicalKey.Space, " ")]
    [InlineData(Key.Enter, PhysicalKey.Enter, null)]
    public Task ToolbarButtonsDoNothingWhileNoteVelocityIsDragged(Key key, PhysicalKey physicalKey, string? keySymbol) => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            var note = AddNote(owner, 100, 2);
            var otherNote = CreateNote(owner, 400, 4);
            owner.AddNote(otherNote);
            owner.AddNote(CreateNote(owner, 600, 5));
            owner.Undo();
            window.Show();
            using var frame = window.CaptureRenderedFrame();

            var canvas = window.FindControl<Canvas>("DrawingCanvas")!;
            var undoButton = window.FindControl<Button>("UndoButton")!;
            var redoButton = window.FindControl<Button>("RedoButton")!;
            var start = ToWindow(window, canvas, new Point(150, note.Y + 10));
            var end = ToWindow(window, canvas, new Point(150, note.Y - 20));
            window.MouseDown(start, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(end, RawInputModifiers.Alt | RawInputModifiers.LeftMouseButton);

            Assert.False(undoButton.IsEffectivelyEnabled, "Undo button must be disabled during the drag.");
            Assert.False(redoButton.IsEffectivelyEnabled, "Redo button must be disabled during the drag.");
            Assert.False(owner.UndoCommand.CanExecute(null), "Undo command must not be executable during the drag.");
            Assert.False(owner.RedoCommand.CanExecute(null), "Redo command must not be executable during the drag.");

            foreach (var button in new[] { undoButton, redoButton })
            {
                button.Focus();
                window.KeyPress(key, RawInputModifiers.None, physicalKey, keySymbol);
                window.KeyRelease(key, RawInputModifiers.None, physicalKey, keySymbol);
            }

            owner.Undo();
            owner.Redo();

            Assert.Equal(new[] { note, otherNote }.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());
            Assert.Equal((SevenBitNumber)100, note.InteractionNote.Velocity);
            Assert.Equal(1, owner.NotesEditHistory.UndoEditsCount);
            Assert.Equal(1, owner.NotesEditHistory.RedoEditsCount);

            window.MouseUp(end, MouseButton.Left, RawInputModifiers.Alt);

            Assert.True(undoButton.IsEffectivelyEnabled, "Undo button must be enabled after the drag ends.");
            Assert.Equal((SevenBitNumber)120, note.Velocity);
            Assert.Equal((SevenBitNumber)120, note.InteractionNote.Velocity);
            Assert.Equal(2, owner.NotesEditHistory.UndoEditsCount);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ProcessingIsUndoneAndRedone(bool asynchronous) => Session.Dispatch(async () =>
    {
        using var owner = new MainWindowViewModel(1400);
        owner.GridStepSize = new MidiTimeSpan(100);
        var first = AddNote(owner, 130, 2);
        var second = AddNote(owner, 330, 3);
        var originalNotes = new[] { first, second };
        var originalStates = originalNotes.Select(n => NoteState.FromNote(n.InteractionNote)).ToArray();

        var operation = new ProcessDataWindowResult { IsQuantizeSelected = true };
        if (asynchronous)
            await owner.ProcessDataAsync(operation);
        else
            owner.ProcessData(operation);

        var processedNotes = owner.Notes.NotesForUi.ToArray();
        Assert.DoesNotContain(first, processedNotes);

        owner.Undo();

        Assert.Equal(originalNotes.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());
        Assert.Equal(originalStates, originalNotes.Select(n => NoteState.FromNote(n.InteractionNote)));
        Assert.Equal(
            originalNotes.Select(n => n.InteractionNote).ToHashSet(),
            owner.MediaCenter.NotesForPlayback.OfType<Note>().ToHashSet());

        owner.Redo();

        Assert.Equal(processedNotes.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());
        Assert.All(owner.Notes.NotesForUi, note => Assert.Equal(0, note.InteractionNote.Time % 100));

        return true;
    }, CancellationToken.None);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task GenerationIsUndoneAndRedone(bool asynchronous) => Session.Dispatch(async () =>
    {
        using var owner = new MainWindowViewModel(1400);
        owner.GridStepSize = new MidiTimeSpan(100);
        var existing = AddNote(owner, 130, 2);

        var operation = new GenerateDataWindowResult
        {
            IsGenerateByScaleSelected = true,
            ScaleIntervals = MusicTheory.ScaleIntervals.Major,
            ScaleRootNote = MusicTheory.NoteName.C,
        };
        if (asynchronous)
            await owner.GenerateDataAsync(operation);
        else
            owner.GenerateData(operation);

        var generatedNotes = owner.Notes.NotesForUi.ToArray();
        Assert.NotEmpty(generatedNotes);
        Assert.DoesNotContain(existing, generatedNotes);

        owner.Undo();

        Assert.Same(existing, Assert.Single(owner.Notes.NotesForUi));
        Assert.Same(existing.InteractionNote, Assert.Single(owner.MediaCenter.NotesForPlayback.OfType<Note>()));

        owner.Redo();

        Assert.Equal(generatedNotes.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());
        Assert.Equal(
            generatedNotes.Select(n => n.InteractionNote).ToHashSet(),
            owner.MediaCenter.NotesForPlayback.OfType<Note>().ToHashSet());

        return true;
    }, CancellationToken.None);

    [Fact]
    public Task NotesOfRecordingTakeAreUndoneTogether() => Session.Dispatch(() =>
    {
        using var owner = new MainWindowViewModel(1400);
        var firstTakeNotes = new[] { CreateNote(owner, 100, 2), CreateNote(owner, 200, 3) };
        var secondTakeNote = CreateNote(owner, 300, 4);

        foreach (var note in firstTakeNotes)
        {
            owner.AddRecordedNote(note);
        }

        owner.EndRecordingTake();
        owner.AddRecordedNote(secondTakeNote);

        Assert.Equal(2, owner.NotesEditHistory.UndoEditsCount);

        owner.Undo();

        Assert.Equal(firstTakeNotes, owner.Notes.NotesForUi);

        owner.Undo();

        Assert.Empty(owner.Notes.NotesForUi);

        owner.Redo();

        Assert.Equal(firstTakeNotes.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());
    }, CancellationToken.None);

    [Fact]
    public Task RecordingTakeIsUndoneTogetherAfterInterleavedManualEdit() => Session.Dispatch(() =>
    {
        using var owner = new MainWindowViewModel(1400);
        var firstRecordedNote = CreateNote(owner, 100, 2);
        var drawnNote = CreateNote(owner, 200, 3);
        var secondRecordedNote = CreateNote(owner, 300, 4);

        owner.AddRecordedNote(firstRecordedNote);
        owner.AddNote(drawnNote);
        owner.AddRecordedNote(secondRecordedNote);

        Assert.Equal(2, owner.NotesEditHistory.UndoEditsCount);

        owner.Undo();

        Assert.Equal(new[] { firstRecordedNote, secondRecordedNote }.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());

        owner.Undo();

        Assert.Empty(owner.Notes.NotesForUi);
        Assert.Empty(owner.MediaCenter.NotesForPlayback.OfType<Note>());

        owner.Redo();

        Assert.Equal(new[] { firstRecordedNote, secondRecordedNote }.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());

        owner.Redo();

        Assert.Equal(new[] { firstRecordedNote, drawnNote, secondRecordedNote }.ToHashSet(), owner.Notes.NotesForUi.ToHashSet());
        Assert.Equal(
            new[] { firstRecordedNote, drawnNote, secondRecordedNote }.Select(n => n.InteractionNote).ToHashSet(),
            owner.MediaCenter.NotesForPlayback.OfType<Note>().ToHashSet());
    }, CancellationToken.None);

    [Fact]
    public Task HistoryKeepsAtMostFiftyEdits() => Session.Dispatch(() =>
    {
        using var owner = new MainWindowViewModel(1400);
        const int notesCount = NotesEditHistory.MaxEditsCount + 10;

        for (var i = 0; i < notesCount; i++)
        {
            owner.AddNote(CreateNote(owner, i * 10, 2));
        }

        Assert.Equal(NotesEditHistory.MaxEditsCount, owner.NotesEditHistory.UndoEditsCount);

        while (owner.CanUndo)
        {
            owner.Undo();
        }

        Assert.Equal(notesCount - NotesEditHistory.MaxEditsCount, owner.Notes.NotesForUi.Count);
        Assert.Equal(NotesEditHistory.MaxEditsCount, owner.NotesEditHistory.RedoEditsCount);
    }, CancellationToken.None);

    [Fact]
    public Task NewEditClearsRedoHistory() => Session.Dispatch(() =>
    {
        using var owner = new MainWindowViewModel(1400);
        owner.AddNote(CreateNote(owner, 100, 2));
        owner.Undo();
        Assert.True(owner.CanRedo, "Undone edit must be redoable.");

        var note = CreateNote(owner, 300, 3);
        owner.AddNote(note);

        Assert.False(owner.CanRedo, "A new edit must clear the redo history.");
        Assert.Same(note, Assert.Single(owner.Notes.NotesForUi));
    }, CancellationToken.None);

    [Fact]
    public Task RestoredNoteKeepsTicksAfterTempoChange() => Session.Dispatch(() =>
    {
        using var owner = new MainWindowViewModel(1400);
        owner.TimeType = TimeType.Metric;
        var note = CreateNote(owner, 960, 2);
        owner.AddNote(note);
        var state = NoteState.FromNote(note.InteractionNote);

        owner.RemoveNotes(new[] { note });
        owner.TempoBpm = 60;
        owner.Undo();

        Assert.Same(note, Assert.Single(owner.Notes.NotesForUi));
        Assert.Equal(state, NoteState.FromNote(note.InteractionNote));
        Assert.Equal(960, note.X);
    }, CancellationToken.None);

    private static NoteViewModel AddNote(MainWindowViewModel owner, double x, int row)
    {
        var note = CreateNote(owner, x, row);
        owner.Notes.Add(note);
        return note;
    }

    private static NoteViewModel CreateNote(MainWindowViewModel owner, double x, int row) =>
        new NoteViewModel(owner) { X = x, Row = row, Width = 100 };

    private static Point ToWindow(Window window, Canvas canvas, Point point) =>
        canvas.TranslatePoint(point, window)!.Value;

    private static void Drag(Window window, Canvas canvas, Point start, Point end,
        RawInputModifiers modifiers = RawInputModifiers.None)
    {
        var startPosition = ToWindow(window, canvas, start);
        var endPosition = ToWindow(window, canvas, end);
        window.MouseDown(startPosition, MouseButton.Left, modifiers);
        window.MouseMove(endPosition, modifiers | RawInputModifiers.LeftMouseButton);
        window.MouseUp(endPosition, MouseButton.Left, modifiers);
    }

    private static void ClickButton(Window window, Button button)
    {
        var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
    }
}
