using Melanchall.DryWetMidi.Interaction;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class NotesCollection
    {
        private readonly MediaCenter _mediaCenter;
        private readonly NotesSelectionManager? _selection;
        private readonly ResettableNotes _notes = new();

        public NotesCollection(MediaCenter mediaCenter, TempoMap tempoMap, NotesSelectionManager? selection = null)
        {
            _mediaCenter = mediaCenter;
            _selection = selection;
            NotesForUi = new ReadOnlyObservableCollection<NoteViewModel>(_notes);
        }

        public ReadOnlyObservableCollection<NoteViewModel> NotesForUi { get; }

        public TempoMap TempoMap => _mediaCenter.TempoMap;

        public long Version { get; private set; }

        public void Add(NoteViewModel noteViewModel)
        {
            ArgumentNullException.ThrowIfNull(noteViewModel);
            if (_notes.Contains(noteViewModel))
                return;
            var note = Prepare(noteViewModel);
            _mediaCenter.NotesForPlayback.Add(note);
            _notes.Add(noteViewModel);
            Version++;
        }

        public void Remove(NoteViewModel noteViewModel)
        {
            if (!_notes.Contains(noteViewModel))
                return;
            _mediaCenter.NotesForPlayback.Remove(noteViewModel.InteractionNote);
            _selection?.RemoveNote(noteViewModel);
            _notes.Remove(noteViewModel);
            Version++;
        }

        public void Clear()
        {
            ReplaceAll(Array.Empty<NoteViewModel>());
        }

        public void ReplaceAll(IEnumerable<NoteViewModel> notes)
        {
            ArgumentNullException.ThrowIfNull(notes);
            var replacement = notes.ToArray();
            var existing = _notes.ToHashSet();
            if (replacement.Distinct().Count() != replacement.Length ||
                replacement.Any(n => n == null || existing.Contains(n)))
                throw new ArgumentException("Replacement notes must be distinct new instances.", nameof(notes));
            ReplaceCollection(replacement);
            _selection?.ClearNotesSelection();
        }

        public void ReplaceNotes(IReadOnlyCollection<NoteViewModel> originals, IEnumerable<NoteViewModel> notes)
        {
            var removed = originals.ToHashSet();
            var replacement = notes.ToArray();
            var existing = _notes.ToHashSet();
            if (!removed.IsSubsetOf(existing) ||
                replacement.Distinct().Count() != replacement.Length ||
                replacement.Any(n => n == null || existing.Contains(n)))
                throw new ArgumentException("Replacement notes must be distinct new instances and originals must exist.", nameof(notes));
            ReplaceCollection(_notes.Where(n => !removed.Contains(n)).Concat(replacement).ToArray());
            if (_selection != null)
                _selection.SelectNotes(_selection.SelectedNotes.Where(n => !removed.Contains(n)));
        }

        private void ReplaceCollection(NoteViewModel[] replacement)
        {
            var playbackNotes = replacement.Select(Prepare).ToArray();
            _mediaCenter.NotesForPlayback.ChangeCollection(() =>
            {
                _mediaCenter.NotesForPlayback.Remove(_notes.Select(n => n.InteractionNote).ToArray());
                _mediaCenter.NotesForPlayback.Add(playbackNotes);
            });
            _notes.ReplaceAll(replacement);
            Version++;
        }

        private Note Prepare(NoteViewModel viewModel)
        {
            var time = TimeConverter.ConvertFrom(viewModel.Time, TempoMap);
            var length = LengthConverter.ConvertFrom(viewModel.Length, time, TempoMap);
            if (time < 0 || length <= 0 || time > long.MaxValue - length)
                throw new ArgumentOutOfRangeException(nameof(viewModel), "Notes require a nonnegative time and positive length.");
            var note = viewModel.InteractionNote;
            note.NoteNumber = viewModel.Note.NoteNumber;
            note.Velocity = viewModel.Velocity;
            note.Time = time;
            note.Length = length;
            return note;
        }

        private sealed class ResettableNotes : ObservableCollection<NoteViewModel>
        {
            public void ReplaceAll(IEnumerable<NoteViewModel> notes)
            {
                Items.Clear();
                foreach (var note in notes)
                    Items.Add(note);
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
                OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }
    }
}
