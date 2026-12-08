using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed partial class NotesSelectionManager : ViewModelBase
    {
        private readonly List<NoteViewModel> _selectedNotes = new ();

        private readonly ReadOnlyCollection<NoteViewModel> _selection;

        public NotesSelectionManager()
        {
            _selection = _selectedNotes.AsReadOnly();
        }

        public IReadOnlyList<NoteViewModel> SelectedNotes => _selection;

        public NoteViewModel? SelectedNote => IsSingleNoteSelected ? SelectedNotes[0] : null;

        public int SelectionCount => _selectedNotes.Count;

        public bool IsMultipleNotesSelected => SelectionCount > 1;

        [ObservableProperty]
        public partial bool IsSingleNoteSelected { get; set; }

        [ObservableProperty]
        public partial bool HasSelectedNotes { get; set; }

        public void SelectSingleNote(NoteViewModel note)
        {
            SelectNotes(new[] { note });
        }

        public void SelectNotes(IEnumerable<NoteViewModel> notes)
        {
            var selection = notes.Distinct().ToArray();
            if (_selectedNotes.SequenceEqual(selection))
                return;
            var selected = selection.ToHashSet();
            foreach (var noteViewModel in _selectedNotes)
            {
                if (!selected.Contains(noteViewModel))
                    noteViewModel.IsSelected = false;
            }
            _selectedNotes.Clear();
            _selectedNotes.AddRange(selection);
            foreach (var note in selection)
                note.IsSelected = true;
            NotifySelectionChanged();
        }

        public void ToggleNote(NoteViewModel note)
        {
            if (_selectedNotes.Contains(note))
                RemoveNote(note);
            else
            {
                note.IsSelected = true;
                _selectedNotes.Add(note);
                NotifySelectionChanged();
            }
        }

        public void ClearNotesSelection() => SelectNotes(System.Array.Empty<NoteViewModel>());

        public void RemoveNote(NoteViewModel note)
        {
            if (!_selectedNotes.Remove(note))
                return;
            note.IsSelected = false;
            NotifySelectionChanged();
        }

        public void NotifySelectionChanged()
        {
            HasSelectedNotes = SelectionCount > 0;
            IsSingleNoteSelected = SelectionCount == 1;
            OnPropertyChanged(nameof(SelectedNotes));
            OnPropertyChanged(nameof(SelectedNote));
            OnPropertyChanged(nameof(SelectionCount));
            OnPropertyChanged(nameof(IsMultipleNotesSelected));
        }
    }
}
