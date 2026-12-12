using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Multimedia;
using Melanchall.DryWetMidi.PianoRoll.Models;
using Melanchall.DryWetMidi.Tools;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public partial class MainWindowViewModel : ViewModelBase, INotesModifier, IPianoRollOperations, IDisposable
    {
        private readonly HashSet<(FourBitNumber Channel, SevenBitNumber NoteNumber)> _activeInputNotes = new();
        private readonly HashSet<(FourBitNumber Channel, SevenBitNumber NoteNumber)> _activePlaybackNotes = new();

        public MainWindowViewModel(double actualScreenWidth)
        {
            MediaCenter = new MediaCenter();
            Notes = new NotesCollection(MediaCenter, TempoMap, NotesSelectionManager);
            MediaCenter.PlayedEvent += OnPlayedEvent;
            MediaCenter.ReceivedEvent += OnReceivedEvent;
            MediaCenter.PropertyChanged += OnMediaCenterPropertyChanged;
            NotesEditHistory.PropertyChanged += OnNotesEditHistoryChanged;

            _projectWidth = actualScreenWidth / (1.0 / Math.Abs(MinZoomX));
            MediaCenter.SetMaxTime(XToTime(_projectWidth - 1), TempoMap);
        }

        private bool _disposed;
        private long _noteEditVersion;
        private long _coordinateVersion;
        private readonly object _midiLock = new();
        private readonly List<MidiEvent> _pendingInput = new();
        private readonly List<MidiEvent> _pendingPlaybackNotes = new();
        private MidiEvent? _pendingPlayedEvent;
        private bool _midiUpdatePending;
        private bool _pendingInputReset;
        private bool _pendingPlaybackReset;

        private void OnPlayedEvent(object? sender, MidiEventPlayedEventArgs e) => QueueMidiUpdate(e.Event, false);
        private void OnMediaCenterPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(MediaCenter.SelectedInputEndpoint) or nameof(MediaCenter.IsRecordingEnabled))
            {
                QueueInputReset();
                return;
            }
            if (e.PropertyName != nameof(MediaCenter.IsPlaying))
                return;
            if (!MediaCenter.IsPlaying)
                QueuePlaybackReset();
            Dispatcher.UIThread.Post(() =>
            {
                if (!_disposed)
                    OnPropertyChanged(nameof(IsPlaying));
            });
        }

        private void QueueInputReset()
        {
            lock (_midiLock)
            {
                if (_disposed)
                    return;
                _pendingInput.Clear();
                _pendingInputReset = true;
                if (_midiUpdatePending)
                    return;
                _midiUpdatePending = true;
            }
            Dispatcher.UIThread.Post(ApplyMidiUpdates, DispatcherPriority.Background);
        }

        private void QueuePlaybackReset()
        {
            lock (_midiLock)
            {
                if (_disposed)
                    return;
                _pendingPlaybackNotes.Clear();
                _pendingPlayedEvent = null;
                _pendingPlaybackReset = true;
                if (_midiUpdatePending)
                    return;
                _midiUpdatePending = true;
            }
            Dispatcher.UIThread.Post(ApplyMidiUpdates, DispatcherPriority.Background);
        }

        private void OnReceivedEvent(object? sender, MidiEventReceivedEventArgs e)
        {
            if (e.Event is NoteOnEvent or NoteOffEvent)
                QueueMidiUpdate(e.Event, true);
        }

        private void QueueMidiUpdate(MidiEvent midiEvent, bool input)
        {
            lock (_midiLock)
            {
                if (_disposed)
                    return;
                if (input)
                {
                    _pendingInput.Add(midiEvent);
                }
                else
                {
                    _pendingPlayedEvent = midiEvent;
                    if (midiEvent is NoteOnEvent or NoteOffEvent)
                        _pendingPlaybackNotes.Add(midiEvent);
                }
                if (_midiUpdatePending)
                    return;
                _midiUpdatePending = true;
            }
            Dispatcher.UIThread.Post(ApplyMidiUpdates, DispatcherPriority.Background);
        }

        private void ApplyMidiUpdates()
        {
            MidiEvent[] input;
            MidiEvent[] playbackNotes;
            MidiEvent? played;
            bool resetInput;
            bool resetPlayback;
            lock (_midiLock)
            {
                _midiUpdatePending = false;
                if (_disposed)
                    return;
                input = _pendingInput.ToArray();
                _pendingInput.Clear();
                playbackNotes = _pendingPlaybackNotes.ToArray();
                _pendingPlaybackNotes.Clear();
                played = _pendingPlayedEvent;
                _pendingPlayedEvent = null;
                resetInput = _pendingInputReset;
                _pendingInputReset = false;
                resetPlayback = _pendingPlaybackReset;
                _pendingPlaybackReset = false;
            }

            if (resetPlayback)
                ActiveEvent = null;
            if (played != null)
                ActiveEvent = played;

            var changed = ResetActiveNotes(_activeInputNotes, resetInput);
            changed |= ResetActiveNotes(_activePlaybackNotes, resetPlayback);
            changed |= UpdateActiveNotes(_activeInputNotes, input);
            changed |= UpdateActiveNotes(_activePlaybackNotes, playbackNotes);

            if (changed)
            {
                OnPropertyChanged(nameof(HasActiveNotes));
                OnPropertyChanged(nameof(ActiveNotesString));
                OnPropertyChanged(nameof(Chord));
            }
        }

        private static bool ResetActiveNotes(
            HashSet<(FourBitNumber Channel, SevenBitNumber NoteNumber)> activeNotes,
            bool reset)
        {
            if (!reset || activeNotes.Count == 0)
                return false;

            activeNotes.Clear();
            return true;
        }

        private static bool UpdateActiveNotes(
            HashSet<(FourBitNumber Channel, SevenBitNumber NoteNumber)> activeNotes,
            IEnumerable<MidiEvent> noteEvents)
        {
            var changed = false;

            foreach (var midiEvent in noteEvents)
            {
                var noteEvent = (NoteEvent)midiEvent;
                var note = (noteEvent.Channel, noteEvent.NoteNumber);
                changed |= midiEvent is NoteOnEvent noteOnEvent && noteOnEvent.Velocity > 0
                    ? activeNotes.Add(note)
                    : activeNotes.Remove(note);
            }

            return changed;
        }

        public void Dispose()
        {
            lock (_midiLock)
            {
                if (_disposed)
                    return;
                _disposed = true;
                _pendingInput.Clear();
                _pendingPlaybackNotes.Clear();
                _pendingPlayedEvent = null;
            }
            MediaCenter.PlayedEvent -= OnPlayedEvent;
            MediaCenter.ReceivedEvent -= OnReceivedEvent;
            MediaCenter.PropertyChanged -= OnMediaCenterPropertyChanged;
            NotesEditHistory.PropertyChanged -= OnNotesEditHistoryChanged;
            MediaCenter.Dispose();
        }

        private readonly double _projectWidth;

        public double ProjectWidth => _projectWidth;

        public NotesSelectionManager NotesSelectionManager { get; } = new NotesSelectionManager();

        public IReadOnlyList<PianoKeyViewModel> PianoKeys { get; } =
            SevenBitNumber.Values.Reverse().Select(i => new PianoKeyViewModel(i)).ToList();

        public NotesCollection Notes { get; }

        public MediaCenter MediaCenter { get; }

        public TempoMap TempoMap => MediaCenter.TempoMap;

        public bool IsPlaying
        {
            get => MediaCenter.IsPlaying;
            set => MediaCenter.SetPlaying(value);
        }

        public void SetPlaybackRegion(ITimeSpan start, ITimeSpan end)
        {
            MediaCenter.SetPlaybackRegion(
                new MidiTimeSpan(TimeConverter.ConvertFrom(start, TempoMap)),
                new MidiTimeSpan(TimeConverter.ConvertFrom(end, TempoMap)));
            IsRegionSet = true;
        }

        public void ClearPlaybackRegion()
        {
            MediaCenter.ClearPlaybackRegion();
            IsRegionSet = false;
        }

        public bool IsTimeSignatureSelectable => TimeType != TimeType.Metric;

        private int _timeSignatureNumerator = 4;

        public int TimeSignatureNumerator
        {
            get => _timeSignatureNumerator;
            set
            {
                if (_timeSignatureNumerator != value)
                {
                    MediaCenter.SetTimeSignature(value, TimeSignatureDenominator);
                    RefreshNoteTimes();
                }

                SetProperty(ref _timeSignatureNumerator, value);
            }
        }

        public int[] TimeSignatureNumerators { get; set; } = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        private int _timeSignatureDenominator = 4;

        public int TimeSignatureDenominator
        {
            get => _timeSignatureDenominator;
            set
            {
                if (_timeSignatureDenominator != value)
                {
                    MediaCenter.SetTimeSignature(TimeSignatureNumerator, value);
                    RefreshNoteTimes();
                }

                SetProperty(ref _timeSignatureDenominator, value);
            }
        }

        public int[] TimeSignatureDenominators { get; set; } = new[] { 1, 2, 4, 8, 16 };

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(RegionWidth), nameof(RegionTimes))]
        public partial double RegionStartX { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(RegionWidth), nameof(RegionTimes))]
        public partial double RegionEndX { get; set; }

        public double RegionWidth => RegionEndX - RegionStartX;

        public string RegionTimes => $"{XToTime(RegionStartX)} – {XToTime(RegionEndX)}";

        [ObservableProperty]
        public partial bool IsRegionSet { get; set; }

        [ObservableProperty]
        public partial bool IsSnappingEnabled { get; set; }

        [ObservableProperty]
        public partial bool FollowPlayhead { get; set; } = true;

        [ObservableProperty]
        public partial bool IsBusy { get; private set; }

        [ObservableProperty]
        public partial MidiEvent? ActiveEvent { get; set; }

        private double _speed = 0.0;

        public double Speed
        {
            get => _speed;
            set
            {
                if (!SetProperty(ref _speed, value))
                    return;

                OnPropertyChanged(nameof(SpeedMultiplier));
                MediaCenter.SetSpeed(GetSpeedMultiplier(_speed));
            }
        }

        // Truncated (not rounded) to two fraction digits for display
        public double SpeedMultiplier => Math.Truncate(GetSpeedMultiplier(_speed) * 100 + 1e-9) / 100;

        private static double GetSpeedMultiplier(double speed)
        {
            if (Math.Abs(speed) < double.Epsilon)
                return 1.0;

            return speed < 0
                ? 1.0 / (-speed)
                : speed;
        }

        private IEnumerable<(FourBitNumber Channel, SevenBitNumber NoteNumber)> ActiveNotes =>
            _activeInputNotes.Concat(_activePlaybackNotes).OrderBy(n => n.NoteNumber);

        public string ActiveNotesString => string.Join(" ", ActiveNotes
            .Select(n => MusicTheory.Note.Get(n.NoteNumber)).Distinct());

        public bool HasActiveNotes => ActiveNotes.Any();

        public string Chord => !ActiveNotes.Any()
            ? "No chord"
            : new MusicTheory.Chord(ActiveNotes.Select(n => MusicTheory.Note.Get(n.NoteNumber).NoteName).Distinct().ToArray())
                .GetNames()
                .OrderBy(n => n.Length)
                .FirstOrDefault() ?? "Chord not recognized";

        private int _tempoBpm = 120;

        public int TempoBpm
        {
            get => _tempoBpm;
            set
            {
                if (_tempoBpm == value)
                    return;

                MediaCenter.SetTempoBpm(value);
                MediaCenter.SetMaxTime(XToTime(_projectWidth - 1), TempoMap);

                _tempoBpm = value;
                OnPropertyChanged(nameof(TempoBpm));
                RefreshNoteTimes();
            }
        }

        public ITimeSpan GetCurrentPlaybackTime()
        {
            return MediaCenter.GetCurrentPlaybackTime(TimeType);
        }

        private void RefreshNoteTimes()
        {
            _coordinateVersion++;
            foreach (var note in Notes.NotesForUi)
            {
                note.Time = note.InteractionNote.TimeAs(GetTimeSpanType(), TempoMap);
                note.Length = note.InteractionNote.LengthAs(GetTimeSpanType(), TempoMap);
                note.NotifyView();
            }
            OnPropertyChanged(nameof(RegionTimes));
        }

        public void SetCurrentPlaybackTime(ITimeSpan time)
        {
            MediaCenter.SetCurrentPlaybackTime(time);
        }

        public void ChangeNote(NoteViewModel note, Func<NoteViewModel, bool> changeAction)
        {
            ArgumentNullException.ThrowIfNull(note);
            ArgumentNullException.ThrowIfNull(changeAction);

            ChangeNotes(new[] { note }, changeAction);
        }

        private void ChangeNoteWithoutHistory(NoteViewModel note, Func<NoteViewModel, bool> changeAction)
        {
            var oldTime = note.Time;
            var oldLength = note.Length;
            var oldPitch = note.Note;
            var oldVelocity = note.Velocity;
            MediaCenter.NotesForPlayback.ChangeObject(note.InteractionNote, n =>
            {
                try
                {
                    if (changeAction(note))
                    {
                        var time = TimeConverter.ConvertFrom(note.Time, TempoMap);
                        var length = LengthConverter.ConvertFrom(note.Length, time, TempoMap);
                        if (time < 0 || length <= 0 || time > long.MaxValue - length)
                            throw new ArgumentOutOfRangeException(nameof(note));
                        var midiNote = (Note)n;
                        midiNote.NoteNumber = note.Note.NoteNumber;
                        midiNote.Velocity = note.Velocity;
                        midiNote.Time = time;
                        midiNote.Length = length;
                        _noteEditVersion++;
                        return;
                    }
                }
                catch
                {
                    Restore();
                    throw;
                }
                Restore();
            });

            void Restore()
            {
                note.Time = oldTime;
                note.Length = oldLength;
                note.Note = oldPitch;
                note.Velocity = oldVelocity;
            }
        }

        public ITimeSpan XToTime(double x, TimeType? overrideTimeType = null)
        {
            var ticks = CoordinateToTicks(x);
            return TimeConverter.ConvertTo(ticks, PianoRollCoordinates.ToTimeSpanType(overrideTimeType ?? TimeType), TempoMap);
        }

        public double TimeToX(ITimeSpan time)
        {
            var ticks = TimeConverter.ConvertFrom(time, TempoMap);
            return ticks;
        }

        public ITimeSpan WidthToLength(double x, double width, TimeType? overrideTimeType = null)
        {
            var timeTicks = CoordinateToTicks(x);
            var lengthTicks = CoordinateToTicks(width);
            return LengthConverter.ConvertTo(lengthTicks, PianoRollCoordinates.ToTimeSpanType(overrideTimeType ?? TimeType), timeTicks, TempoMap);
        }

        private static long CoordinateToTicks(double value)
        {
            if (!double.IsFinite(value) || value < 0 || value >= long.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(value));
            return checked((long)Math.Round(value));
        }

        public const double RowHeight = PianoRollCoordinates.RowHeight;

        public MusicTheory.Note GetNote(double y)
        {
            var row = Math.Clamp((int)Math.Round(y / RowHeight), 0, PianoRollCoordinates.TotalRows - 1);
            int noteNumber = PianoRollCoordinates.TotalRows - 1 - row;
            return MusicTheory.Note.Get((SevenBitNumber)noteNumber);
        }

        public double SnapX(double rawX, out ITimeSpan snappedTime, bool force = false)
        {
            if (!IsSnappingEnabled && !force)
            {
                snappedTime = null;
                return rawX;
            }

            var rawTime = XToTime(rawX, TimeType.Metric);

            var lowTime = rawTime.Round(TimeSpanRoundingPolicy.RoundDown, (MidiTimeSpan)0, GridStepSize, TempoMap);
            var upTime = rawTime.Round(TimeSpanRoundingPolicy.RoundUp, (MidiTimeSpan)0, GridStepSize, TempoMap);
            snappedTime = Math.Abs(TimeConverter.ConvertFrom(lowTime, TempoMap) - TimeConverter.ConvertFrom(rawTime, TempoMap)) < Math.Abs(TimeConverter.ConvertFrom(upTime, TempoMap) - TimeConverter.ConvertFrom(rawTime, TempoMap)) ? lowTime : upTime;

            return TimeToX(snappedTime);
        }

        public void GenerateData(GenerateDataWindowResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            if (!result.IsGenerateByScaleSelected)
                return;
            var notes = GenerateNotes(result.ScaleIntervals.ToArray(), result.ScaleRootNote,
                GridStepSize.Clone(), TempoMap.Clone(), _projectWidth);
            ReplaceNotesWithHistory(Notes.NotesForUi.ToArray(), notes.Select(CreateNoteViewModel).ToArray(), true);
        }

        public async Task GenerateDataAsync(GenerateDataWindowResult result)
        {
            Dispatcher.UIThread.VerifyAccess();
            ArgumentNullException.ThrowIfNull(result);
            if (!result.IsGenerateByScaleSelected)
                return;
            BeginDataOperation();
            try
            {
                MediaCenter.SetPlaying(false);
                var intervals = result.ScaleIntervals.ToArray();
                var root = result.ScaleRootNote;
                var step = GridStepSize.Clone();
                var map = TempoMap.Clone();
                var width = _projectWidth;
                var type = GetTimeSpanType();
                var version = Notes.Version;
                var editVersion = _noteEditVersion;
                var coordinateVersion = _coordinateVersion;
                var notes = await Task.Run(() => PrepareCalculatedNotes(
                    GenerateNotes(intervals, root, step, map, width), type, map)).ConfigureAwait(false);
                await Dispatcher.UIThread.InvokeAsync(() => ApplyCalculatedNotes(notes, version, editVersion, coordinateVersion));
            }
            finally
            {
                await Dispatcher.UIThread.InvokeAsync(() => IsBusy = false);
            }
        }

        private static Note[] GenerateNotes(MusicTheory.Interval[] intervals, MusicTheory.NoteName root,
            ITimeSpan step, TempoMap map, double projectWidth)
        {
            var scale = new MusicTheory.Scale(intervals, root);
            var pitches = MusicTheory.ScaleUtilities.GetNotes(scale).ToArray();
            if (pitches.Length == 0)
                throw new ArgumentException("The scale contains no notes.", nameof(intervals));
            var generated = new List<Note>();
            long position = 0;
            while (position < projectWidth)
            {
                var length = LengthConverter.ConvertFrom(step, position, map);
                if (length <= 0 || position > long.MaxValue - length)
                    throw new ArgumentException("Grid step must advance time.", nameof(step));
                if (position + length > projectWidth)
                    break;
                generated.Add(new Note(pitches[generated.Count % pitches.Length].NoteNumber, length, position)
                {
                    Velocity = (SevenBitNumber)100
                });
                position += length;
            }
            return generated.ToArray();
        }

        public void ProcessData(ProcessDataWindowResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            if (!HasProcessSelection(result))
                return;
            var selection = NotesSelectionManager.SelectedNotes.ToArray();
            var targets = selection.Length > 0 ? selection : Notes.NotesForUi.ToArray();
            var notes = targets.Select(n => (Note)n.InteractionNote.Clone()).ToArray();
            var processed = ProcessNotes(notes, result, GridStepSize.Clone(), TempoMap.Clone());
            ApplyProcessedNotes(targets, processed.Select(CreateNoteViewModel).ToArray(), selection.Length > 0);
        }

        public async Task ProcessDataAsync(ProcessDataWindowResult result)
        {
            Dispatcher.UIThread.VerifyAccess();
            ArgumentNullException.ThrowIfNull(result);
            if (!HasProcessSelection(result))
                return;
            BeginDataOperation();
            try
            {
                MediaCenter.SetPlaying(false);
                var selection = NotesSelectionManager.SelectedNotes.ToArray();
                var targets = selection.Length > 0 ? selection : Notes.NotesForUi.ToArray();
                var notes = targets.Select(n => (Note)n.InteractionNote.Clone()).ToArray();
                var step = GridStepSize.Clone();
                var type = GetTimeSpanType();
                var map = TempoMap.Clone();
                var version = Notes.Version;
                var editVersion = _noteEditVersion;
                var coordinateVersion = _coordinateVersion;
                var processed = await Task.Run(() => PrepareCalculatedNotes(
                    ProcessNotes(notes, result, step, map), type, map)).ConfigureAwait(false);
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    if (!CanApplyCalculatedNotes(version, editVersion, coordinateVersion))
                        return;
                    ApplyProcessedNotes(targets, processed.Select(CreateCalculatedNoteViewModel).ToArray(), selection.Length > 0);
                });
            }
            finally
            {
                await Dispatcher.UIThread.InvokeAsync(() => IsBusy = false);
            }
        }

        private void ApplyProcessedNotes(NoteViewModel[] targets, NoteViewModel[] processed, bool selectResults)
        {
            ReplaceNotesWithHistory(targets, processed, false);
            if (selectResults)
                NotesSelectionManager.SelectNotes(processed);
        }

        private void BeginDataOperation()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (IsBusy)
                throw new InvalidOperationException("A data operation is already running.");
            IsBusy = true;
        }

        private static bool HasProcessSelection(ProcessDataWindowResult result) => result.IsMergeSelected || result.IsQuantizeSelected || (result.IsSplitSelected &&
            (result.IsSplitAtDistanceSelected || result.IsSplitByGridSelected ||
             result.IsSplitByPartsNumberSelected || result.IsSplitByStepSelected));

        internal static Note[] ProcessNotes(Note[] notes, ProcessDataWindowResult result, ITimeSpan gridStep, TempoMap map)
        {
            if (result.IsQuantizeSelected)
            {
                new Quantizer().Quantize(notes, new SteppedGrid(gridStep), map, result.QuantizingSettings);
                return notes;
            }

            if (result.IsMergeSelected)
                return notes.MergeObjects(map, new ObjectsMergingSettings
                {
                    Tolerance = result.Tolerance ?? throw new ArgumentNullException(nameof(result.Tolerance)),
                    VelocityMergingPolicy = result.VelocityMergingPolicy,
                    OffVelocityMergingPolicy = result.OffVelocityMergingPolicy
                }).Cast<Note>().ToArray();

            return SplitNotes(notes, result, gridStep, map);
        }

        internal static Note[] SplitNotes(Note[] notes, ProcessDataWindowResult result, ITimeSpan gridStep, TempoMap map)
        {
            static ITimeSpan GetStep(ITimeSpan? step, TempoMap map)
            {
                if (step == null)
                    throw new ArgumentNullException(nameof(step));
                if (TimeConverter.ConvertFrom(step, map) <= 0)
                    throw new ArgumentOutOfRangeException(nameof(step), "The time span must be positive.");
                return step;
            }

            if (result.IsSplitAtDistanceSelected)
                return (result.SplitByRatio
                    ? notes.SplitObjectsAtDistance(result.Ratio, result.LengthType, result.From, map)
                    : notes.SplitObjectsAtDistance(GetStep(result.Distance, map), result.From, map))
                    .Cast<Note>().ToArray();
            if (result.IsSplitByGridSelected)
                return notes.SplitObjectsByGrid(new SteppedGrid(gridStep), map).Cast<Note>().ToArray();
            if (result.IsSplitByPartsNumberSelected)
                return notes.SplitObjectsByPartsNumber(result.PartsNumber, result.LengthType, map).Cast<Note>().ToArray();
            if (result.IsSplitByStepSelected)
                return notes.SplitObjectsByStep(GetStep(result.Step, map), map).Cast<Note>().ToArray();
            throw new InvalidOperationException("No split method was selected.");
        }

        private sealed record CalculatedNote(Note Note, ITimeSpan Time, ITimeSpan Length);

        private static CalculatedNote[] PrepareCalculatedNotes(Note[] notes, TimeSpanType type, TempoMap map)
        {
            return notes.Select(note =>
            {
                if (note.Time < 0 || note.Length <= 0 || note.Time > long.MaxValue - note.Length)
                    throw new ArgumentException("Calculated notes require nonnegative times and positive lengths.");
                return new CalculatedNote(note, note.TimeAs(type, map), note.LengthAs(type, map));
            }).ToArray();
        }

        private void ApplyCalculatedNotes(CalculatedNote[] notes, long version, long editVersion, long coordinateVersion)
        {
            if (!CanApplyCalculatedNotes(version, editVersion, coordinateVersion))
                return;
            ReplaceNotesWithHistory(Notes.NotesForUi.ToArray(), notes.Select(CreateCalculatedNoteViewModel).ToArray(), true);
        }

        private bool CanApplyCalculatedNotes(long version, long editVersion, long coordinateVersion)
        {
            if (_disposed)
                return false;
            if (Notes.Version != version || _noteEditVersion != editVersion || _coordinateVersion != coordinateVersion)
                throw new InvalidOperationException("Notes or time settings changed during calculation; please retry.");
            return true;
        }

        private NoteViewModel CreateCalculatedNoteViewModel(CalculatedNote note) => new NoteViewModel(this)
        {
            InteractionNote = note.Note,
            Velocity = note.Note.Velocity,
            Note = note.Note.GetMusicTheoryNote(),
            Time = note.Time,
            Length = note.Length
        };

        public NoteViewModel CreateNoteViewModel(Note note) => new NoteViewModel(this)
        {
            InteractionNote = note,
            Velocity = note.Velocity,
            Note = note.GetMusicTheoryNote(),
            Time = note.TimeAs(GetTimeSpanType(), TempoMap),
            Length = note.LengthAs(GetTimeSpanType(), TempoMap)
        };
    }
}
