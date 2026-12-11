using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;

namespace Melanchall.DryWetMidi.PianoRoll
{
    /// <summary>
    /// Bounded undo/redo history of notes edits.
    /// </summary>
    public sealed class NotesEditHistory : ObservableObject
    {
        public const int MaxEditsCount = 50;

        private readonly LinkedList<NotesEdit> _undoEdits = new();
        private readonly Stack<NotesEdit> _redoEdits = new();

        public bool CanUndo => _undoEdits.Count > 0;

        public bool CanRedo => _redoEdits.Count > 0;

        public int UndoEditsCount => _undoEdits.Count;

        public int RedoEditsCount => _redoEdits.Count;

        public void Add(NotesEdit edit)
        {
            ArgumentNullException.ThrowIfNull(edit);

            if (edit.IsEmpty)
                return;

            // Notes of a recording take are merged into the take's edit even if other edits were made after it:
            // those edits can't reference notes added later, so the take is undone and redone as a whole.
            var recordingTakeEdit = FindRecordingTakeEdit(edit.RecordingTake);
            if (recordingTakeEdit != null)
                recordingTakeEdit.AppendRecordingNotes(edit);
            else
            {
                _undoEdits.AddLast(edit);
                if (_undoEdits.Count > MaxEditsCount)
                    _undoEdits.RemoveFirst();
            }

            _redoEdits.Clear();
            NotifyStateChanged();
        }

        /// <summary>
        /// Reverts the last edit with <paramref name="undoAction"/>; the edit becomes redoable only
        /// if the action completes successfully.
        /// </summary>
        public bool Undo(Action<NotesEdit> undoAction)
        {
            ArgumentNullException.ThrowIfNull(undoAction);

            var edit = _undoEdits.Last?.Value;
            if (edit == null)
                return false;

            undoAction(edit);

            _undoEdits.RemoveLast();
            _redoEdits.Push(edit);
            NotifyStateChanged();
            return true;
        }

        /// <summary>
        /// Reapplies the last undone edit with <paramref name="redoAction"/>; the edit becomes undoable
        /// again only if the action completes successfully.
        /// </summary>
        public bool Redo(Action<NotesEdit> redoAction)
        {
            ArgumentNullException.ThrowIfNull(redoAction);

            if (!_redoEdits.TryPeek(out var edit))
                return false;

            redoAction(edit);

            _redoEdits.Pop();
            _undoEdits.AddLast(edit);
            NotifyStateChanged();
            return true;
        }

        private NotesEdit? FindRecordingTakeEdit(object? recordingTake)
        {
            if (recordingTake == null)
                return null;

            for (var node = _undoEdits.Last; node != null; node = node.Previous)
            {
                if (ReferenceEquals(node.Value.RecordingTake, recordingTake))
                    return node.Value;
            }

            return null;
        }

        private void NotifyStateChanged()
        {
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanRedo));
            OnPropertyChanged(nameof(UndoEditsCount));
            OnPropertyChanged(nameof(RedoEditsCount));
        }
    }
}
