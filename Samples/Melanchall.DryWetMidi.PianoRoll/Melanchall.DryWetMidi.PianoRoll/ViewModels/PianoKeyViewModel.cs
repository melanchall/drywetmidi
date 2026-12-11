using Avalonia.Media;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.MusicTheory;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class PianoKeyViewModel
    {
        public PianoKeyViewModel(SevenBitNumber noteNumber)
        {
            NoteNumber = noteNumber;
            Note = Note.Get(noteNumber);
            Label = Note.NoteName == NoteName.C ? Note.ToString() : string.Empty;
            IsSharp =
                Note.NoteName == NoteName.CSharp ||
                Note.NoteName == NoteName.DSharp ||
                Note.NoteName == NoteName.FSharp ||
                Note.NoteName == NoteName.GSharp ||
                Note.NoteName == NoteName.ASharp;
            RowBackground = RowBrushes[IsSharp ? 1 : 0];
        }

        private static readonly IBrush[] RowBrushes =
        [
            new SolidColorBrush(PianoRollColors.NaturalKeyColor),
            new SolidColorBrush(PianoRollColors.SharpKeyRowColor)
        ];

        public SevenBitNumber NoteNumber { get; }

        public string Label { get; }

        public Note Note { get; }

        public bool IsSharp { get; }

        public double Y => (PianoRollCoordinates.TotalRows - 1 - NoteNumber) * PianoRollCoordinates.RowHeight;

        public IBrush RowBackground { get; }
    }
}
