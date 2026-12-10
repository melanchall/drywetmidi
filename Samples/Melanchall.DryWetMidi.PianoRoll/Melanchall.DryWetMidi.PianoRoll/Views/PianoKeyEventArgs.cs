using Melanchall.DryWetMidi.Common;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class PianoKeyEventArgs : EventArgs
    {
        public PianoKeyEventArgs(SevenBitNumber noteNumber)
        {
            NoteNumber = noteNumber;
        }

        public SevenBitNumber NoteNumber { get; }
    }
}
