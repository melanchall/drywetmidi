using System;
using System.Collections.Generic;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed record NoteChange(NoteViewModel Note, NoteState OldState, NoteState NewState);

    /// <summary>
    /// A single undoable step: notes removed from and added to the piano roll, and changes of notes that stay in it.
    /// </summary>
    public sealed class NotesEdit
    {
        private List<NoteViewModel>? _recordingNotes;

        public NotesEdit(
            IEnumerable<NoteViewModel> removedNotes,
            IEnumerable<NoteViewModel> addedNotes,
            IEnumerable<NoteChange> changedNotes,
            object? recordingTake = null)
        {
            ArgumentNullException.ThrowIfNull(removedNotes);
            ArgumentNullException.ThrowIfNull(addedNotes);
            ArgumentNullException.ThrowIfNull(changedNotes);

            RemovedNotes = removedNotes.ToArray();
            AddedNotes = addedNotes.ToArray();
            ChangedNotes = changedNotes.ToArray();
            RecordingTake = recordingTake;
        }

        public IReadOnlyList<NoteViewModel> RemovedNotes { get; }

        public IReadOnlyList<NoteViewModel> AddedNotes { get; private set; }

        public IReadOnlyList<NoteChange> ChangedNotes { get; }

        /// <summary>
        /// Identifies the recording take the edit belongs to; all edits of the same take are merged into one.
        /// </summary>
        public object? RecordingTake { get; }

        public bool IsEmpty => RemovedNotes.Count == 0 && AddedNotes.Count == 0 && ChangedNotes.Count == 0;

        public static NotesEdit Add(IEnumerable<NoteViewModel> notes, object? recordingTake = null) =>
            new(Array.Empty<NoteViewModel>(), notes, Array.Empty<NoteChange>(), recordingTake);

        public static NotesEdit Remove(IEnumerable<NoteViewModel> notes) =>
            new(notes, Array.Empty<NoteViewModel>(), Array.Empty<NoteChange>());

        public static NotesEdit Replace(IEnumerable<NoteViewModel> removedNotes, IEnumerable<NoteViewModel> addedNotes) =>
            new(removedNotes, addedNotes, Array.Empty<NoteChange>());

        public static NotesEdit Change(IEnumerable<NoteChange> changedNotes) =>
            new(Array.Empty<NoteViewModel>(), Array.Empty<NoteViewModel>(), changedNotes);

        internal void AppendRecordingNotes(NotesEdit nextEdit)
        {
            if (_recordingNotes == null)
            {
                _recordingNotes = new List<NoteViewModel>(AddedNotes);
                AddedNotes = _recordingNotes;
            }

            _recordingNotes.AddRange(nextEdit.AddedNotes);
        }
    }
}
