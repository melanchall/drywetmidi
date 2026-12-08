using CommunityToolkit.Mvvm.ComponentModel;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.PianoRoll.Models;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public partial class NoteViewModel : ViewModelBase
    {
        public NoteViewModel(IPianoRollOperations pianoRollOperations)
        {
            PianoRollOperations = pianoRollOperations;
        }

        internal IPianoRollOperations PianoRollOperations { get; }

        public int Row
        {
            get => PianoRollCoordinates.TotalRows - 1 - Note.NoteNumber;
            set => Note = MusicTheory.Note.Get((SevenBitNumber)(PianoRollCoordinates.TotalRows - 1 -
                Math.Clamp(value, 0, PianoRollCoordinates.TotalRows - 1)));
        }

        public double X
        {
            get => PianoRollOperations.TimeToX(Time);
            set => Time = PianoRollOperations.XToTime(value, TimeType.Metric);
        }

        public double Width
        {
            get => PianoRollOperations.TimeToX(Time.Add(Length, TimeSpanMode.TimeLength)) - X;
            set => Length = PianoRollOperations.WidthToLength(X, value, TimeType.Metric);
        }

        public double Y => Row * PianoRollCoordinates.RowHeight;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(X), nameof(Width))]
        public partial ITimeSpan Time { get; set; } = new MidiTimeSpan(0);

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Width))]
        public partial ITimeSpan Length { get; set; } = new MidiTimeSpan(1);

        [ObservableProperty]
        public partial bool IsSelected { get; set; }

        private MusicTheory.Note _note = MusicTheory.Note.Get((SevenBitNumber)0);

        public MusicTheory.Note Note
        {
            get => _note;
            set
            {
                if (!SetProperty(ref _note, value))
                    return;

                OnPropertyChanged(nameof(Row));
                OnPropertyChanged(nameof(Y));
            }
        }

        private SevenBitNumber _velocity = (SevenBitNumber)100;

        public SevenBitNumber Velocity
        {
            get => _velocity;
            set
            {
                if (!SetProperty(ref _velocity, value))
                    return;

            }
        }

        public Note InteractionNote { get; set; } = new Note((SevenBitNumber)0);

        public void NotifyView()
        {
            OnPropertyChanged(nameof(Note));
            OnPropertyChanged(nameof(Time));
            OnPropertyChanged(nameof(Length));
            OnPropertyChanged(nameof(Velocity));
            OnPropertyChanged(nameof(X));
            OnPropertyChanged(nameof(Width));
            OnPropertyChanged(nameof(Row));
            OnPropertyChanged(nameof(Y));
        }
    }
}
