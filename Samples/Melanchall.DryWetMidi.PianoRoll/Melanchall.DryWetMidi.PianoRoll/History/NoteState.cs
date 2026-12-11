using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;

namespace Melanchall.DryWetMidi.PianoRoll
{
    /// <summary>
    /// Editable properties of a note; times and lengths are in ticks so that the state
    /// doesn't depend on the current time type, tempo or time signature.
    /// </summary>
    public readonly record struct NoteState(
        SevenBitNumber NoteNumber,
        SevenBitNumber Velocity,
        long Time,
        long Length)
    {
        public static NoteState FromNote(Note note) => new(
            note.NoteNumber,
            note.Velocity,
            note.Time,
            note.Length);
    }
}
