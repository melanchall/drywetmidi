using CommunityToolkit.Mvvm.Input;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public partial class MainWindowViewModel
    {
        private object? _recordingTake;
        private int _notesDragsCount;

        public NotesEditHistory NotesEditHistory { get; } = new();

        public bool CanUndo => !IsBusy && !IsNotesDragging && NotesEditHistory.CanUndo;

        public bool CanRedo => !IsBusy && !IsNotesDragging && NotesEditHistory.CanRedo;

        /// <summary>
        /// Gets a value indicating whether notes are being dragged; undo and redo are unavailable
        /// until the drag ends, so that they can't change notes edited by the drag.
        /// </summary>
        public bool IsNotesDragging => _notesDragsCount > 0;

        [RelayCommand(CanExecute = nameof(CanUndo))]
        public void Undo()
        {
            if (!CanUndo)
                return;

            NotesEditHistory.Undo(edit => ApplyNotesEdit(
                edit.AddedNotes,
                edit.RemovedNotes,
                edit.ChangedNotes.Reverse().Select(change => (change.Note, change.OldState))));
        }

        [RelayCommand(CanExecute = nameof(CanRedo))]
        public void Redo()
        {
            if (!CanRedo)
                return;

            NotesEditHistory.Redo(edit => ApplyNotesEdit(
                edit.RemovedNotes,
                edit.AddedNotes,
                edit.ChangedNotes.Select(change => (change.Note, change.NewState))));
        }

        /// <summary>
        /// Adds a note to the piano roll as a separate undoable edit.
        /// </summary>
        public void AddNote(NoteViewModel note)
        {
            ArgumentNullException.ThrowIfNull(note);

            AddNote(note, null);
        }

        /// <summary>
        /// Adds a recorded note; all notes recorded until <see cref="EndRecordingTake"/> is called
        /// are undone and redone together.
        /// </summary>
        public void AddRecordedNote(NoteViewModel note)
        {
            ArgumentNullException.ThrowIfNull(note);

            _recordingTake ??= new object();
            AddNote(note, _recordingTake);
        }

        public void EndRecordingTake()
        {
            _recordingTake = null;
        }

        /// <summary>
        /// Marks the start of a notes drag; each call must be paired with <see cref="EndNotesDrag"/>.
        /// </summary>
        public void BeginNotesDrag()
        {
            _notesDragsCount++;
            if (_notesDragsCount == 1)
                OnNotesDraggingChanged();
        }

        public void EndNotesDrag()
        {
            if (_notesDragsCount == 0)
                return;

            _notesDragsCount--;
            if (_notesDragsCount == 0)
                OnNotesDraggingChanged();
        }

        /// <summary>
        /// Removes notes from the piano roll as a single undoable edit.
        /// </summary>
        public void RemoveNotes(IEnumerable<NoteViewModel> notes)
        {
            ArgumentNullException.ThrowIfNull(notes);

            var removedNotes = notes
                .Distinct()
                .Where(Notes.NotesForUi.Contains)
                .ToArray();

            foreach (var note in removedNotes)
            {
                Notes.Remove(note);
            }

            NotesEditHistory.Add(NotesEdit.Remove(removedNotes));
        }

        /// <summary>
        /// Changes the specified notes as a single undoable edit.
        /// </summary>
        public void ChangeNotes(IEnumerable<NoteViewModel> notes, Func<NoteViewModel, bool> changeAction)
        {
            ArgumentNullException.ThrowIfNull(notes);
            ArgumentNullException.ThrowIfNull(changeAction);

            var changes = new List<NoteChange>();

            try
            {
                foreach (var note in notes.Distinct().ToArray())
                {
                    var oldState = NoteState.FromNote(note.InteractionNote);
                    ChangeNoteWithoutHistory(note, changeAction);

                    var newState = NoteState.FromNote(note.InteractionNote);
                    if (newState != oldState)
                        changes.Add(new NoteChange(note, oldState, newState));
                }
            }
            finally
            {
                NotesEditHistory.Add(NotesEdit.Change(changes));
            }
        }

        private void AddNote(NoteViewModel note, object? recordingTake)
        {
            if (Notes.NotesForUi.Contains(note))
                return;

            Notes.Add(note);
            NotesEditHistory.Add(NotesEdit.Add(new[] { note }, recordingTake));
        }

        private void ReplaceNotesWithHistory(IReadOnlyCollection<NoteViewModel> removedNotes, NoteViewModel[] addedNotes, bool replaceAll)
        {
            if (replaceAll)
                Notes.ReplaceAll(addedNotes);
            else
                Notes.ReplaceNotes(removedNotes, addedNotes);

            NotesEditHistory.Add(NotesEdit.Replace(removedNotes, addedNotes));
        }

        private void ApplyNotesEdit(
            IReadOnlyCollection<NoteViewModel> notesToRemove,
            IReadOnlyCollection<NoteViewModel> notesToAdd,
            IEnumerable<(NoteViewModel Note, NoteState State)> noteStates)
        {
            // Notes stay out of the piano roll while undone, so their time spans may be stale if tempo or
            // time signature has changed since; restore them from the ticks preserved in the MIDI notes.
            foreach (var note in notesToAdd)
            {
                note.Time = new MidiTimeSpan(note.InteractionNote.Time);
                note.Length = new MidiTimeSpan(note.InteractionNote.Length);
            }

            if (notesToRemove.Count > 0 || notesToAdd.Count > 0)
                Notes.ReplaceNotes(notesToRemove, notesToAdd);

            foreach (var (note, state) in noteStates)
            {
                ChangeNoteWithoutHistory(note, n =>
                {
                    n.Note = MusicTheory.Note.Get(state.NoteNumber);
                    n.Velocity = state.Velocity;
                    n.Time = new MidiTimeSpan(state.Time);
                    n.Length = new MidiTimeSpan(state.Length);
                    return true;
                });
            }
        }

        private void OnNotesEditHistoryChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NotesEditHistory.CanUndo))
            {
                OnPropertyChanged(nameof(CanUndo));
                UndoCommand.NotifyCanExecuteChanged();
            }
            else if (e.PropertyName == nameof(NotesEditHistory.CanRedo))
            {
                OnPropertyChanged(nameof(CanRedo));
                RedoCommand.NotifyCanExecuteChanged();
            }
        }

        partial void OnIsBusyChanged(bool value)
        {
            OnUndoRedoAvailabilityChanged();
        }

        private void OnNotesDraggingChanged()
        {
            OnPropertyChanged(nameof(IsNotesDragging));
            OnUndoRedoAvailabilityChanged();
        }

        private void OnUndoRedoAvailabilityChanged()
        {
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanRedo));
            UndoCommand.NotifyCanExecuteChanged();
            RedoCommand.NotifyCanExecuteChanged();
        }
    }
}
