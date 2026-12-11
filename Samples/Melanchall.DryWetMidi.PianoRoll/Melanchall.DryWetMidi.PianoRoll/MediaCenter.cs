using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Multimedia;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed partial class MediaCenter : ObservableObject, IDisposable
    {
        public static readonly SevenBitNumber KeyboardNoteVelocity = (SevenBitNumber)100;

        public event EventHandler<MidiEventPlayedEventArgs>? PlayedEvent;
        public event EventHandler<MidiEventReceivedEventArgs>? ReceivedEvent;

        private readonly Playback _playback;
        private readonly HashSet<MidiEndpoint> _ownedEndpoints = new();
        private bool _isRecordingEnabled = true;
        private volatile bool _disposed;
        private TimedEvent _setTempoEvent = new(new SetTempoEvent(), 0);
        private TimedEvent _timeSignatureEvent = new(new TimeSignatureEvent(), 0);
        private readonly TimedEvent _endEvent = new(new MarkerEvent("END"));
        private OutputEndpoint? _keyboardNoteEndpoint;
        private SevenBitNumber? _keyboardNoteNumber;

        public MediaCenter()
        {
            MidiWatcherBootstrap.Initialize();
            _isMidiAvailable = MidiWatcherBootstrap.IsAvailable;
            MidiFunctionsStatus = MidiWatcherBootstrap.Status;
            NotesForPlayback.Add(_setTempoEvent);
            NotesForPlayback.Add(_timeSignatureEvent);
            NotesForPlayback.Add(_endEvent);
            _playback = new Playback(NotesForPlayback, TempoMap.Create(new TicksPerQuarterNoteTimeDivision(192)), new PlaybackSettings
            {
                CalculateTempoMap = true,
                ClockSettings = IsMidiAvailable ? null : new MidiClockSettings
                {
                    CreateTickGeneratorCallback = () => new RegularPrecisionTickGenerator(),
                },
            });
            _playback.Loop = true;
            _playback.EventPlayed += OnEventPlayed;

            if (!IsMidiAvailable)
                return;

            MidiWatcherBootstrap.EndpointAdded += OnEndpointAdded;
            MidiWatcherBootstrap.EndpointRemoved += OnEndpointRemoved;
            TryMidiOperation(() =>
            {
                foreach (var endpoint in OutputEndpoint.GetAll())
                {
                    _ownedEndpoints.Add(endpoint);
                    OutputEndpoints.Add(endpoint);
                    AddEndpointSelectionItem(OutputEndpointItems, endpoint);
                }

                foreach (var endpoint in InputEndpoint.GetAll())
                {
                    _ownedEndpoints.Add(endpoint);
                    InputEndpoints.Add(endpoint);
                    AddEndpointSelectionItem(InputEndpointItems, endpoint);
                }

                SelectedOutputEndpoint = OutputEndpoints.FirstOrDefault(x => x.Name == "Microsoft GS Wavetable Synth");
            });
        }

        public TempoMap TempoMap => _playback.TempoMap;

        [ObservableProperty]
        public partial bool IsPlaying { get; private set; }

        private bool _isMidiAvailable;
        public bool IsMidiAvailable
        {
            get => _isMidiAvailable;
            private set => SetProperty(ref _isMidiAvailable, value);
        }

        public MidiFunctionsStatus MidiFunctionsStatus { get; }

        [ObservableProperty]
        public partial string? MidiOperationError { get; private set; }

        public bool IsRecordingEnabled
        {
            get => _isRecordingEnabled;
            set
            {
                if (_disposed || !SetProperty(ref _isRecordingEnabled, value))
                    return;

                if (SelectedInputEndpoint is not { } endpoint)
                    return;

                TryMidiOperation(() =>
                {
                    if (value)
                        endpoint.StartEventsListening();
                    else
                        endpoint.StopEventsListening();
                });
            }
        }

        public ObservableTimedObjectsCollection NotesForPlayback { get; } = new();
        public ObservableCollection<OutputEndpoint> OutputEndpoints { get; } = new();
        public ObservableCollection<InputEndpoint> InputEndpoints { get; } = new();
        public EndpointSelectionItems OutputEndpointItems { get; } = new();
        public EndpointSelectionItems InputEndpointItems { get; } = new();

        private OutputEndpoint? _selectedOutputEndpoint;
        public OutputEndpoint? SelectedOutputEndpoint
        {
            get => _selectedOutputEndpoint;
            set
            {
                if (_disposed || ReferenceEquals(_selectedOutputEndpoint, value))
                    return;

                SetPlaying(false);
                if (TryMidiOperation(() => _playback.OutputEndpoint = value))
                    SetProperty(ref _selectedOutputEndpoint, value);
            }
        }

        private InputEndpoint? _selectedInputEndpoint;
        public InputEndpoint? SelectedInputEndpoint
        {
            get => _selectedInputEndpoint;
            set
            {
                if (_disposed || ReferenceEquals(_selectedInputEndpoint, value))
                    return;

                DetachInput(_selectedInputEndpoint);
                SetProperty(ref _selectedInputEndpoint, value);
                if (value == null)
                    return;

                value.EventReceived += OnEventReceived;
                if (!TryMidiOperation(() =>
                {
                    value.SilentNoteOnPolicy = SilentNoteOnPolicy.NoteOff;
                    if (IsRecordingEnabled)
                        value.StartEventsListening();
                }))
                {
                    DetachInput(value);
                    SetProperty(ref _selectedInputEndpoint, null, nameof(SelectedInputEndpoint));
                }
            }
        }

        public void SetPlaybackRegion(ITimeSpan start, ITimeSpan end)
        {
            _playback.PlaybackStart = start;
            _playback.PlaybackEnd = end;
        }

        public void ClearPlaybackRegion()
        {
            _playback.PlaybackStart = null;
            _playback.PlaybackEnd = null;
        }

        public void MoveToStart() => _playback.MoveToStart();

        private void OnEventPlayed(object? sender, MidiEventPlayedEventArgs e)
        {
            if (!_disposed)
                PlayedEvent?.Invoke(sender, e);
        }

        private void OnEventReceived(object? sender, MidiEventReceivedEventArgs e)
        {
            if (!_disposed && ReferenceEquals(sender, _selectedInputEndpoint))
                ReceivedEvent?.Invoke(sender, e);
        }

        public ITimeSpan GetCurrentPlaybackTime(TimeType timeType)
            => _playback.GetCurrentTime(PianoRollCoordinates.ToTimeSpanType(timeType));

        public void SetCurrentPlaybackTime(ITimeSpan time) => _playback.MoveToTime(time);

        public void SetTimeSignature(int numerator, int denominator)
        {
            var midiEvent = new TimeSignatureEvent(checked((byte)numerator), checked((byte)denominator));
            _timeSignatureEvent = ReplaceTempoMapEvent(_timeSignatureEvent, midiEvent);
        }

        private void OnEndpointAdded(object? sender, EndpointAddedRemovedEventArgs e)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_disposed)
                {
                    DisposeEndpoint(e.Endpoint);
                    return;
                }

                if (e.Endpoint is OutputEndpoint output && !OutputEndpoints.Any(x => x.Id == output.Id))
                {
                    _ownedEndpoints.Add(output);
                    OutputEndpoints.Add(output);
                    AddEndpointSelectionItem(OutputEndpointItems, output);
                }
                else if (e.Endpoint is InputEndpoint input && !InputEndpoints.Any(x => x.Id == input.Id))
                {
                    _ownedEndpoints.Add(input);
                    InputEndpoints.Add(input);
                    AddEndpointSelectionItem(InputEndpointItems, input);
                }
                else if (!_ownedEndpoints.Contains(e.Endpoint))
                {
                    DisposeEndpoint(e.Endpoint);
                }
            });
        }

        private void OnEndpointRemoved(object? sender, EndpointAddedRemovedEventArgs e)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!_disposed)
                {
                    // Watcher notifications contain a new wrapper, not the enumerated instance.
                    if (e.Endpoint is OutputEndpoint output)
                    {
                        var existing = OutputEndpoints.FirstOrDefault(x => x.Id == output.Id);
                        if (existing != null)
                        {
                            if (ReferenceEquals(_keyboardNoteEndpoint, existing))
                            {
                                _keyboardNoteEndpoint = null;
                                _keyboardNoteNumber = null;
                            }

                            if (ReferenceEquals(SelectedOutputEndpoint, existing))
                            {
                                SetPlaying(false);
                                TryMidiOperation(() => _playback.OutputEndpoint = null);
                                SetProperty(ref _selectedOutputEndpoint, null, nameof(SelectedOutputEndpoint));
                            }
                            OutputEndpoints.Remove(existing);
                            OutputEndpointItems.RemoveEndpoint(existing);
                            _ownedEndpoints.Remove(existing);
                            DisposeEndpoint(existing);
                        }
                    }
                    else if (e.Endpoint is InputEndpoint input)
                    {
                        var existing = InputEndpoints.FirstOrDefault(x => x.Id == input.Id);
                        if (existing != null)
                        {
                            if (ReferenceEquals(SelectedInputEndpoint, existing))
                                SelectedInputEndpoint = null;
                            InputEndpoints.Remove(existing);
                            InputEndpointItems.RemoveEndpoint(existing);
                            _ownedEndpoints.Remove(existing);
                            DisposeEndpoint(existing);
                        }
                    }
                }
                DisposeEndpoint(e.Endpoint);
            });
        }

        public void PlayPause() => SetPlaying(!IsPlaying);

        /// <summary>
        /// Sends Note On event for the specified note to the selected output endpoint, turning off
        /// the previous note started by this method.
        /// </summary>
        public void StartKeyboardNote(SevenBitNumber noteNumber)
        {
            if (_disposed)
                return;

            StopKeyboardNote();

            if (SelectedOutputEndpoint is not { } endpoint)
                return;

            if (TryMidiOperation(() => endpoint.SendEvent(new NoteOnEvent(noteNumber, KeyboardNoteVelocity))))
            {
                _keyboardNoteEndpoint = endpoint;
                _keyboardNoteNumber = noteNumber;
            }
        }

        /// <summary>
        /// Sends Note Off event for the note started by <see cref="StartKeyboardNote"/> to the endpoint
        /// the note was sent to.
        /// </summary>
        public void StopKeyboardNote()
        {
            if (_keyboardNoteEndpoint is not { } endpoint || _keyboardNoteNumber is not { } noteNumber)
                return;

            _keyboardNoteEndpoint = null;
            _keyboardNoteNumber = null;

            TryMidiOperation(() => endpoint.SendEvent(new NoteOffEvent(noteNumber, SevenBitNumber.MinValue)));
        }

        public void SetPlaying(bool playing)
        {
            if (_disposed)
                return;

            TryMidiOperation(() =>
            {
                if (playing && !_playback.IsRunning)
                    _playback.Start();
                else if (!playing && _playback.IsRunning)
                    _playback.Stop();
            });
            IsPlaying = _playback.IsRunning;
        }

        public void SetTempoBpm(int bpm)
        {
            var midiEvent = new SetTempoEvent(Tempo.FromBeatsPerMinute(bpm).MicrosecondsPerQuarterNote);
            _setTempoEvent = ReplaceTempoMapEvent(_setTempoEvent, midiEvent);
        }

        // Playback ignores tempo map events equal to the current tempo map values, so changing
        // such an event in place has no effect. Replacing the event lets Playback update its tempo map.
        private TimedEvent ReplaceTempoMapEvent(TimedEvent oldEvent, MidiEvent newMidiEvent)
        {
            var newEvent = new TimedEvent(newMidiEvent, oldEvent.Time);

            NotesForPlayback.Remove(oldEvent);
            NotesForPlayback.Add(newEvent);

            return newEvent;
        }

        public void SetMaxTime(ITimeSpan time, TempoMap tempoMap)
            => NotesForPlayback.ChangeObject(_endEvent, obj => ((TimedEvent)obj).SetTime(time, tempoMap));

        public void SetSpeed(double speed) => _playback.Speed = speed;

        private void DetachInput(InputEndpoint? endpoint)
        {
            if (endpoint == null)
                return;

            endpoint.EventReceived -= OnEventReceived;
            TryMidiOperation(endpoint.StopEventsListening);
        }

        private bool TryMidiOperation(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                MidiOperationError = $"MIDI operation failed: {ex.Message}";
                return false;
            }
        }

        private void AddEndpointSelectionItem(EndpointSelectionItems items, MidiEndpoint endpoint)
        {
            DeviceInformation? device = null;
            TryMidiOperation(() => device = endpoint.GetDeviceInformation());
            TryMidiOperation(() => items.AddEndpoint(endpoint, device));
        }

        private void DisposeEndpoint(MidiEndpoint endpoint)
            => TryMidiOperation(endpoint.Dispose);

        public void Dispose()
        {
            if (_disposed)
                return;

            StopKeyboardNote();
            _disposed = true;
            MidiWatcherBootstrap.EndpointAdded -= OnEndpointAdded;
            MidiWatcherBootstrap.EndpointRemoved -= OnEndpointRemoved;
            _playback.EventPlayed -= OnEventPlayed;
            DetachInput(_selectedInputEndpoint);
            TryMidiOperation(_playback.Stop);
            TryMidiOperation(() => _playback.OutputEndpoint = null);
            TryMidiOperation(_playback.Dispose);
            foreach (var endpoint in _ownedEndpoints)
                DisposeEndpoint(endpoint);
            _ownedEndpoints.Clear();
            _selectedInputEndpoint = null;
            _selectedOutputEndpoint = null;
            IsPlaying = false;
            PlayedEvent = null;
            ReceivedEvent = null;
        }
    }
}
