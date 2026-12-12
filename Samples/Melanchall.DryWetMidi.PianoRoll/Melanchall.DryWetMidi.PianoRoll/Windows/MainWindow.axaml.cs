using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Multimedia;
using Melanchall.DryWetMidi.PianoRoll.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public partial class MainWindow : Window
    {
        public const double RowHeight = PianoRollCoordinates.RowHeight;
        private const double MinButtonWidth = PianoRollCoordinates.MinNoteWidth;
        private const int TotalRows = PianoRollCoordinates.TotalRows;

        // ── Scroll sync ──────────────────────────────────────────────────────────

        private bool _isSyncing;

        // ── Interaction state ────────────────────────────────────────────────────

        private enum DrawState { None, Drawing, Selecting }
        private DrawState _drawState = DrawState.None;
        private double _dragStart;
        private double _pointerDownX;
        private IPointer? _drawingPointer;
        private ITimeSpan _dragStartTime;
        private int _drawingRow;
        private Point _selectionStart;
        private NoteViewModel[] _selectionBeforeDrag = Array.Empty<NoteViewModel>();

        private const double DragThreshold = 4.0;
        private bool _isDragThresholdPassed = false;
        private readonly VisibleNotesCollection _visibleNotes;
        private bool _animationPending;
        private bool _closed;
        private TimeSpan _lastTimeDisplay;

        // ── Init ─────────────────────────────────────────────────────────────────

        public MainWindow()
        {
            var primaryScreen = Screens.Primary;
            double screenWidth = primaryScreen?.Bounds.Width ?? 1920;

            var vm = new MainWindowViewModel(screenWidth);
            vm.MediaCenter.ReceivedEvent += OnEventReceived;

            DataContext = ViewModel = vm;

            InitializeComponent();
            ToolTip.SetTip(UndoButton, $"Undo the last notes edit ({PianoRollHelpContent.GetUndoShortcut(OperatingSystem.IsMacOS())}).");
            ToolTip.SetTip(RedoButton, $"Redo the last undone notes edit ({PianoRollHelpContent.GetRedoShortcut(OperatingSystem.IsMacOS())}).");
            LayoutUpdated += OnLayoutUpdated;
            _visibleNotes = new VisibleNotesCollection(vm.Notes.NotesForUi);
            NotesItemsControl.ItemsSource = _visibleNotes.Items;
            vm.PropertyChanged += OnViewModelChanged;
            vm.MediaCenter.PropertyChanged += OnMediaCenterChanged;

            ScrollB.ScrollChanged += OnScrollBChanged;
            ScrollC.ScrollChanged += OnScrollCChanged;

            DrawingCanvas.PointerMoved += OnCanvasPointerMoved;
            DrawingCanvas.PointerReleased += OnCanvasPointerReleased;
            DrawingCanvas.PointerWheelChanged += OnCanvasPointerWheelChanged;
            DrawingCanvas.PointerCaptureLost += OnCanvasPointerCaptureLost;

            PianoKeysItemsControl.PointerWheelChanged += OnPointerWheelChanged;
            PianoKeysItemsControl.KeyPressed += OnPianoKeyPressed;
            PianoKeysItemsControl.KeyReleased += OnPianoKeyReleased;

            UpdateCurrentTime();

            UpdateViewport();
        }

        protected override void OnClosed(EventArgs e)
        {
            _closed = true;
            LayoutUpdated -= OnLayoutUpdated;
            ViewModel.PropertyChanged -= OnViewModelChanged;
            ViewModel.MediaCenter.PropertyChanged -= OnMediaCenterChanged;
            ViewModel.MediaCenter.ReceivedEvent -= OnEventReceived;
            PianoKeysItemsControl.KeyPressed -= OnPianoKeyPressed;
            PianoKeysItemsControl.KeyReleased -= OnPianoKeyReleased;
            _visibleNotes.Dispose();
            ViewModel.Dispose();
            base.OnClosed(e);
        }

        internal void ShowScreenshotDialog(string screenshot, Action onOpened)
        {
            Window dialog = screenshot switch
            {
                "Generate" => new GenerateDataWindow(),
                "Process" => new ProcessDataWindow(PianoRollCoordinates.ToTimeSpanType(ViewModel.TimeType), ViewModel.GridStepSize),
                _ => throw new ArgumentException("Unknown screenshot window.", nameof(screenshot)),
            };

            dialog.Opened += (_, _) => onOpened();
            _ = dialog.ShowDialog(this);
        }

        private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.IsPlaying))
            {
                if (ViewModel.IsPlaying)
                    QueueAnimation();
                else
                {
                    ClearRecordingPreviews();
                    UpdateCurrentTime();
                }
            }
            else if (e.PropertyName is nameof(MainWindowViewModel.ZoomLevelX) or nameof(MainWindowViewModel.ZoomLevelY))
            {
                UpdateViewport();
                UpdatePlayheadMarkerPosition();
            }
        }

        private void UpdateViewport()
        {
            if (_closed || _visibleNotes == null)
                return;
            var zoomX = ViewModel.ZoomLevelX;
            var zoomY = ViewModel.ZoomLevelY;
            var left = ScrollC.Offset.X / zoomX;
            var right = (ScrollC.Offset.X + ScrollC.Viewport.Width) / zoomX;
            PianoRollGrid.VisibleStart = PianoRollRuler.VisibleStart = left;
            PianoRollGrid.VisibleEnd = PianoRollRuler.VisibleEnd = right;
            _visibleNotes.UpdateViewport(new Rect(left, ScrollC.Offset.Y / zoomY,
                ScrollC.Viewport.Width / zoomX, ScrollC.Viewport.Height / zoomY));
        }

        private void OnMediaCenterChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(MediaCenter.SelectedInputEndpoint) or nameof(MediaCenter.IsRecordingEnabled))
                ClearRecordingPreviews();
        }

        private void ClearRecordingPreviews()
        {
            foreach (var border in _recBorders.Values)
                DrawingCanvas.Children.Remove(border);
            _recBorders.Clear();
            ViewModel.EndRecordingTake();
        }

        private void QueueAnimation()
        {
            if (_closed || _animationPending || !ViewModel.IsPlaying)
                return;
            _animationPending = true;
            RequestAnimationFrame(OnAnimationFrameTick);
        }

        private async void OpenGenerateDataWindow_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new GenerateDataWindow();

            var result = await dialog.ShowDialog<GenerateDataWindowResult>(this);
            if (result != null)
            {
                try
                {
                    await ViewModel.GenerateDataAsync(result);
                    OperationStatus.Text = string.Empty;
                }
                catch (Exception ex)
                {
                    OperationStatus.Text = $"Generation failed: {ex.Message}";
                }
            }
        }

        private async void OpenProcessDataWindow_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ProcessDataWindow(PianoRollCoordinates.ToTimeSpanType(ViewModel.TimeType), ViewModel.GridStepSize);

            var result = await dialog.ShowDialog<ProcessDataWindowResult>(this);
            if (result != null)
            {
                try
                {
                    await ViewModel.ProcessDataAsync(result);
                    OperationStatus.Text = string.Empty;
                }
                catch (Exception ex)
                {
                    OperationStatus.Text = $"Processing failed: {ex.Message}";
                }
            }
        }

        private MainWindowViewModel ViewModel { get; }

        private void OnTimeTypeSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            UpdateCurrentTime();
        }

        private readonly Dictionary<(FourBitNumber Channel, SevenBitNumber Pitch), Border> _recBorders = new();

        private sealed class RecordingNoteInfo
        {
            public SevenBitNumber Velocity;

        }

        private void OnEventReceived(object? sender, MidiEventReceivedEventArgs e)
        {
            if (e.Event is not NoteEvent)
                return;

            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (_closed || ViewModel.IsBusy || !ViewModel.IsPlaying || !ViewModel.MediaCenter.IsRecordingEnabled ||
                    !ReferenceEquals(sender, ViewModel.MediaCenter.SelectedInputEndpoint))
                    return;
                if (e.Event is NoteOnEvent noteOnEvent)
                {
                    var key = (noteOnEvent.Channel, noteOnEvent.NoteNumber);
                    if (_recBorders.Remove(key, out var previous))
                        DrawingCanvas.Children.Remove(previous);
                    var border = new Border
                    {
                        Background = Brushes.Red,
                        Width = 0,
                        Height = RowHeight,
                        IsHitTestVisible = false,
                    };

                    _recBorders[key] = border;
                    DrawingCanvas.Children.Add(border);

                    var left = ViewModel.TimeToX(ViewModel.GetCurrentPlaybackTime());
                    if (ViewModel.IsSnappingEnabled)
                        left = ViewModel.SnapX(left, out _);

                    border.Tag = new RecordingNoteInfo
                    {
                        Velocity = noteOnEvent.Velocity,
                    };

                    Canvas.SetLeft(border, left);
                    Canvas.SetTop(border, (127 - noteOnEvent.NoteNumber) * RowHeight);
                }
                else if (e.Event is NoteOffEvent noteOffEvent)
                {
                    if (_recBorders.Remove((noteOffEvent.Channel, noteOffEvent.NoteNumber), out var border))
                    {
                        DrawingCanvas.Children.Remove(border);

                        var right = ViewModel.TimeToX(ViewModel.GetCurrentPlaybackTime());
                        if (ViewModel.IsSnappingEnabled)
                            right = ViewModel.SnapX(right, out _);

                        var width = right - Canvas.GetLeft(border);
                        if (width > 0)
                        {
                            border.Width = right - Canvas.GetLeft(border);

                            var tag = (RecordingNoteInfo)border.Tag;

                            AddButtonToCanvas(Canvas.GetLeft(border), (127 - noteOffEvent.NoteNumber),
                                border.Width, tag.Velocity, noteOffEvent.Channel, isRecorded: true);
                        }
                    }
                }
            });
        }

        private void OnAnimationFrameTick(TimeSpan elapsed)
        {
            _animationPending = false;
            if (_closed || !ViewModel.IsPlaying)
                return;
            var time = ViewModel.GetCurrentPlaybackTime();
            var targetX = ViewModel.TimeToX(time);
            SetPlayheadPosition(targetX);

            if (ViewModel.FollowPlayhead)
            {
                var maxScroll = Math.Max(0, ScrollC.Extent.Width - ScrollC.Viewport.Width);
                var offset = Math.Clamp(targetX * ViewModel.ZoomLevelX - ScrollC.Viewport.Width / 2, 0, maxScroll);
                if (Math.Abs(offset - ScrollC.Offset.X) > 0.1)
                    ScrollC.Offset = ScrollC.Offset.WithX(offset);
            }

            if (elapsed - _lastTimeDisplay >= TimeSpan.FromMilliseconds(50))
            {
                UpdateCurrentTime(time);
                _lastTimeDisplay = elapsed;
            }

            foreach (var border in _recBorders.Values)
                border.Width = Math.Max(0, targetX - Canvas.GetLeft(border));
            QueueAnimation();
        }

        private void SetPlayheadPosition(double x)
        {
            if (Playhead.RenderTransform is TransformGroup group &&
                group.Children.Count > 1 && group.Children[1] is TranslateTransform translation)
                translation.X = x - Playhead.Width / 2;
            UpdatePlayheadMarkerPosition();
        }

        private void UpdatePlayheadMarkerPosition()
        {
            if (PlayheadMarker.RenderTransform is TranslateTransform translation &&
                Playhead.TranslatePoint(new Point(1.5, 0), PlayheadMarkerLayer) is { } position)
                translation.X = position.X - 6;
        }

        private void OnLayoutUpdated(object? sender, EventArgs e) => UpdatePlayheadMarkerPosition();

        private void Window_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _drawState != DrawState.None)
            {
                _drawingPointer?.Capture(null);
                e.Handled = true;
                return;
            }

            if (HandleHistoryHotkey(e))
            {
                e.Handled = true;
                return;
            }

            if (HandlePlaybackHotkey(e))
            {
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Delete)
            {
                var focusedElement = this.FocusManager?.GetFocusedElement() as Control;
                if (focusedElement == DrawingCanvas || focusedElement is NoteControl)
                {
                    ViewModel.RemoveNotes(ViewModel.NotesSelectionManager.SelectedNotes.ToArray());
                    e.Handled = true;
                }
            }
        }

        private bool HandleHistoryHotkey(KeyEventArgs e)
        {
            var hotkeyConfiguration = this.GetPlatformSettings()?.HotkeyConfiguration;
            var isUndo = hotkeyConfiguration?.Undo.Any(gesture => gesture.Matches(e)) ??
                (e.Key == Key.Z && e.KeyModifiers == KeyModifiers.Control);
            var isRedo = hotkeyConfiguration?.Redo.Any(gesture => gesture.Matches(e)) ??
                ((e.Key == Key.Y && e.KeyModifiers == KeyModifiers.Control) ||
                 (e.Key == Key.Z && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift)));
            if (!isUndo && !isRedo)
                return false;

            // Text inputs handle their own undo, and notes must not change under an ongoing drag.
            var focusedElement = FocusManager?.GetFocusedElement();
            if (focusedElement is TextBox || ViewModel.IsNotesDragging || _drawState != DrawState.None)
                return false;

            if (isUndo)
                ViewModel.UndoCommand.Execute(null);
            else
                ViewModel.RedoCommand.Execute(null);

            return true;
        }

        private bool HandlePlaybackHotkey(KeyEventArgs e)
        {
            if (e.Key != Key.Space || e.KeyModifiers != KeyModifiers.None)
                return false;

            // Text inputs need Space for typing.
            var focusedElement = FocusManager?.GetFocusedElement();
            if (focusedElement is TextBox || ViewModel.IsBusy)
                return false;

            ViewModel.IsPlaying = !ViewModel.IsPlaying;
            return true;
        }

        private void MoveToStartButton_Click(object? sender, RoutedEventArgs e)
        {
            ViewModel.MediaCenter.MoveToStart();

            var playbackTime = ViewModel.GetCurrentPlaybackTime();

            SetPlayheadPosition(ViewModel.TimeToX(playbackTime));

            ScrollC.Offset = new Vector(0, ScrollC.Offset.Y);

            UpdateCurrentTime(playbackTime);
        }

        // ── Scroll sync ──────────────────────────────────────────────────────────

        private void OnScrollBChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (_isSyncing) return;
            _isSyncing = true;
            ScrollC.Offset = ScrollC.Offset.WithY(ScrollB.Offset.Y);
            _isSyncing = false;
            UpdateViewport();
        }

        private void OnScrollCChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (_isSyncing) return;
            _isSyncing = true;
            ScrollB.Offset = ScrollB.Offset.WithY(ScrollC.Offset.Y);
            _isSyncing = false;
            ScrollRuler.Offset = ScrollRuler.Offset.WithX(ScrollC.Offset.X);
            UpdatePlayheadMarkerPosition();
            UpdateViewport();
        }

        // ── Drawing (canvas empty area) ──────────────────────────────────────────

        private void OnCanvasPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.Handled)
                return;
            if (_drawState != DrawState.None)
                return;

            if (!e.GetCurrentPoint(DrawingCanvas).Properties.IsLeftButtonPressed)
                return;

            var pos = e.GetPosition(DrawingCanvas);
            int row = (int)(pos.Y / RowHeight);
            if (row < 0 || row >= TotalRows)
                return;

            DrawingCanvas.Focus();
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                _drawState = DrawState.Selecting;
                _selectionStart = pos;
                _selectionBeforeDrag = ViewModel.NotesSelectionManager.SelectedNotes.ToArray();
            }
            else
            {
                ViewModel.NotesSelectionManager.ClearNotesSelection();
                _drawState = DrawState.Drawing;
            }
            _drawingPointer = e.Pointer;
            _pointerDownX = pos.X;
            _dragStart = ViewModel.SnapX(Math.Clamp(pos.X, 0, ViewModel.ProjectWidth), out _dragStartTime);
            _drawingRow = row;
            _isDragThresholdPassed = false;

            e.Pointer.Capture(DrawingCanvas);
            e.Handled = true;
        }

        private void OnCanvasPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_drawState == DrawState.None || !ReferenceEquals(e.Pointer, _drawingPointer)) return;

            var pos = e.GetPosition(DrawingCanvas);
            if (_drawState == DrawState.Selecting)
            {
                UpdateRectangleSelection(pos);
                e.Handled = true;
                return;
            }

            if (!_isDragThresholdPassed)
            {
                double distanceX = Math.Abs(pos.X - _pointerDownX) * ViewModel.ZoomLevelX;

                if (distanceX > DragThreshold)
                {
                    _isDragThresholdPassed = true;

                    Canvas.SetLeft(DrawPreview, _dragStart);
                    Canvas.SetTop(DrawPreview, _drawingRow * RowHeight);
                    DrawPreview.Width = 0;
                    DrawPreview.IsVisible = true;
                }
            }

            if (_isDragThresholdPassed)
            {
                var snappedPosX = ViewModel.SnapX(Math.Clamp(pos.X, 0, ViewModel.ProjectWidth), out _);
                Canvas.SetLeft(DrawPreview, Math.Min(snappedPosX, _dragStart));
                DrawPreview.Width = Math.Abs(snappedPosX - _dragStart);
            }
        }

        private void OnCanvasPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_drawState == DrawState.None || !ReferenceEquals(e.Pointer, _drawingPointer)) return;

            if (_drawState == DrawState.Selecting)
            {
                UpdateRectangleSelection(e.GetPosition(DrawingCanvas));
                _drawState = DrawState.None;
                _drawingPointer = null;
                _selectionBeforeDrag = Array.Empty<NoteViewModel>();
                SelectionPreview.IsVisible = false;
                e.Pointer.Capture(null);
                e.Handled = true;
                return;
            }
            _drawState = DrawState.None;
            _drawingPointer = null;
            e.Pointer.Capture(null);
            var pos = e.GetPosition(DrawingCanvas);

            if (_isDragThresholdPassed)
            {
                DrawPreview.IsVisible = false;

                var snappedPosX = ViewModel.SnapX(Math.Clamp(pos.X, 0, ViewModel.ProjectWidth), out _);
                double x = Math.Min(snappedPosX, _dragStart);
                double w = Math.Abs(snappedPosX - _dragStart);

                if (w >= MinButtonWidth)
                    AddButtonToCanvas(x, _drawingRow, w, (SevenBitNumber)100);
            }
            // ── SCENARIO B: User simply clicked -> Move Playhead position! ────────
            else
            {
                // 1. Convert the original press coordinate X to your custom ITimeSpan
                ITimeSpan clickedTime = _dragStartTime;
                if (clickedTime == null)
                    clickedTime = ViewModel.XToTime(_dragStart, TimeType.Metric);

                // 3. Persist the updated time value down to your playback service context
                ViewModel.SetCurrentPlaybackTime(clickedTime);

                SetPlayheadPosition(_dragStart);
                UpdateCurrentTime();
            }

            _drawState = DrawState.None;
            e.Handled = true;

        }

        private void OnCanvasPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            if (_drawState == DrawState.None)
                return;
            if (_drawState == DrawState.Selecting)
            {
                var existing = ViewModel.Notes.NotesForUi.ToHashSet();
                ViewModel.NotesSelectionManager.SelectNotes(_selectionBeforeDrag.Where(existing.Contains));
            }
            _drawState = DrawState.None;
            _drawingPointer = null;
            _isDragThresholdPassed = false;
            DrawPreview.IsVisible = false;
            SelectionPreview.IsVisible = false;
            _selectionBeforeDrag = Array.Empty<NoteViewModel>();
        }

        private void UpdateRectangleSelection(Point position)
        {
            if (!_isDragThresholdPassed)
            {
                var dx = Math.Abs(position.X - _selectionStart.X) * ViewModel.ZoomLevelX;
                var dy = Math.Abs(position.Y - _selectionStart.Y) * ViewModel.ZoomLevelY;
                if (Math.Max(dx, dy) <= DragThreshold)
                    return;
                _isDragThresholdPassed = true;
            }
            var rectangle = new Rect(_selectionStart, position).Normalize();
            Canvas.SetLeft(SelectionPreview, rectangle.Left);
            Canvas.SetTop(SelectionPreview, rectangle.Top);
            SelectionPreview.Width = rectangle.Width;
            SelectionPreview.Height = rectangle.Height;
            SelectionPreview.IsVisible = true;
            ViewModel.NotesSelectionManager.SelectNotes(_selectionBeforeDrag.Concat(
                ViewModel.Notes.NotesForUi.Where(note =>
                    rectangle.Intersects(new Rect(note.X, note.Y, note.Width, RowHeight)))));
        }

        // ── Drawn button creation ────────────────────────────────────────────────

        private void AddButtonToCanvas(double x, int row, double width, SevenBitNumber velocity,
            FourBitNumber channel = default, bool isRecorded = false)
        {
            if (!double.IsFinite(x) || !double.IsFinite(width) ||
                x < 0 || Math.Round(width) <= 0 || row < 0 || row >= TotalRows)
                return;

            var note = new Note(ViewModel.GetNote(row * RowHeight).NoteNumber,
                (long)Math.Round(width), (long)Math.Round(x))
            {
                Velocity = velocity,
                Channel = channel
            };

            var noteViewModel = ViewModel.CreateNoteViewModel(note);
            if (isRecorded)
                ViewModel.AddRecordedNote(noteViewModel);
            else
                ViewModel.AddNote(noteViewModel);
        }

        private void OnGridStepSizeSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox)
            {
                if (comboBox.SelectedItem == null)
                    return;

                if (comboBox.SelectedItem is ITimeSpan selectedStep)
                    ViewModel.GridStepSize = selectedStep;
            }
        }

        private void OnCanvasPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            HandleCtrlWheelZooming(
                e,
                zoom => ViewModel.ZoomX = zoom,
                () => ViewModel.ZoomX,
                ViewModel.MinZoomX,
                ViewModel.MaxZoomX);
        }

        private void OnPianoKeyPressed(object? sender, PianoKeyEventArgs e)
        {
            ViewModel.MediaCenter.StartKeyboardNote(e.NoteNumber);
        }

        private void OnPianoKeyReleased(object? sender, PianoKeyEventArgs e)
        {
            ViewModel.MediaCenter.StopKeyboardNote();
        }

        private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            HandleCtrlWheelZooming(
                e,
                zoom => ViewModel.ZoomY = zoom,
                () => ViewModel.ZoomY,
                ViewModel.MinZoomY,
                ViewModel.MaxZoomY);
        }

        private void HandleCtrlWheelZooming(
            PointerWheelEventArgs e,
            Action<double> setZoom,
            Func<double> getZoom,
            double minZoom,
            double maxZoom)
        {
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                setZoom(getZoom() + e.Delta.Y * 0.01);
                if (getZoom() < minZoom) setZoom(minZoom);
                if (getZoom() > maxZoom) setZoom(maxZoom);
                e.Handled = true;
            }
        }

        private void UpdateCurrentTime(ITimeSpan? playbackTime = null)
        {
            if (CurrentTime == null)
                return;

            playbackTime ??= ViewModel.GetCurrentPlaybackTime();

            var result = playbackTime.ToString();

            switch (playbackTime)
            {
                case MetricTimeSpan metricTime:
                    result = $"{metricTime.Hours:D2}:{metricTime.Minutes:D2}:{metricTime.Seconds:D2}.{metricTime.Milliseconds:D3}";
                    break;
                case BarBeatTicksTimeSpan barBeatTicksTimeSpan:
                    result = $"{barBeatTicksTimeSpan.Bars:00}.{barBeatTicksTimeSpan.Beats:00}.{barBeatTicksTimeSpan.Ticks:D3}";
                    break;
                case BarBeatFractionTimeSpan barBeatFractionTimeSpan:
                    result = $"{barBeatFractionTimeSpan.Bars:00}_{barBeatFractionTimeSpan.Beats}";
                    break;
            }

            CurrentTime.Text = result;
        }

        private async void PianoRollHelpButton_Click(object? sender, RoutedEventArgs e)
        {
            await new PianoRollHelpWindow().ShowDialog(this);
        }
    }
}