using Melanchall.DryWetMidi.Interaction;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public interface INotesModifier
    {
        TempoMap TempoMap { get; }

        void ChangeNote(NoteViewModel note, Func<NoteViewModel, bool> changeAction);
    }
}
