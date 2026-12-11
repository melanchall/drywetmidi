using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public class NoteControl : Control
    {
        public static readonly StyledProperty<IBrush?> FillProperty =
            AvaloniaProperty.Register<NoteControl, IBrush?>(nameof(Fill));
        public static readonly StyledProperty<IBrush?> SelectedFillProperty =
            AvaloniaProperty.Register<NoteControl, IBrush?>(nameof(SelectedFill));
        public static readonly StyledProperty<IBrush> BorderBrushProperty =
            AvaloniaProperty.Register<NoteControl, IBrush>(nameof(BorderBrush), Brushes.Black);
        public static readonly StyledProperty<double> ZoomLevelYProperty =
            AvaloniaProperty.Register<NoteControl, double>(nameof(ZoomLevelY), 1);
        public static readonly StyledProperty<double> ZoomLevelXProperty =
            AvaloniaProperty.Register<NoteControl, double>(nameof(ZoomLevelX), 1);
        public static readonly StyledProperty<bool> IsSelectedProperty =
            AvaloniaProperty.Register<NoteControl, bool>(nameof(IsSelected));
        public static readonly StyledProperty<double> NoteYProperty =
            AvaloniaProperty.Register<NoteControl, double>(nameof(NoteY), -1);

        public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
        public IBrush? SelectedFill { get => GetValue(SelectedFillProperty); set => SetValue(SelectedFillProperty, value); }
        public IBrush BorderBrush { get => GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
        public double ZoomLevelY { get => GetValue(ZoomLevelYProperty); set => SetValue(ZoomLevelYProperty, value); }
        public double ZoomLevelX { get => GetValue(ZoomLevelXProperty); set => SetValue(ZoomLevelXProperty, value); }
        public bool IsSelected { get => GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
        public double NoteY { get => GetValue(NoteYProperty); set => SetValue(NoteYProperty, value); }

        public bool IsDragging => _dragMode != DragMode.None;

        private enum DragMode { None, ResizingLeft, ResizingRight, Moving, ChangingVelocity }
        private DragMode _dragMode;
        private Point _dragStartCanvas;
        private double _startLeft, _startTop, _startWidth;
        private double _previewLeft, _previewTop, _previewWidth;
        private Canvas? _canvas;
        private NoteViewModel? _dragNote;
        private MainWindowViewModel? _dragOwner;
        private IPointer? _pointer;
        private ITransform? _originalTransform;
        private (NoteViewModel Note, double Left, int Row, double Width, NoteControl? Control, ITransform? Transform)[]? _editedNotes;
        private bool _pointerMoved;
        private SevenBitNumber _startVelocity;
        private SevenBitNumber _previewVelocity;
        private double _velocityDragStartY;
        private Visual? _velocityDragRoot;
        private VelocityEditor? _velocityEditor;

        static NoteControl()
        {
            FocusableProperty.OverrideDefaultValue<NoteControl>(true);
            AffectsRender<NoteControl>(ZoomLevelYProperty, ZoomLevelXProperty, FillProperty, SelectedFillProperty, BorderBrushProperty, IsSelectedProperty, NoteYProperty);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed ||
                DataContext is not NoteViewModel note ||
                note.PianoRollOperations is not MainWindowViewModel owner)
                return;
            var canvas = this.GetVisualAncestors().OfType<Canvas>().FirstOrDefault();
            if (canvas == null || _dragMode != DragMode.None)
                return;
            Focus();
            e.Handled = true;
            if (e.KeyModifiers.HasFlag(KeyModifiers.Alt))
            {
                StartVelocityChanging(note, owner, e);
                return;
            }

            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                owner.NotesSelectionManager.ToggleNote(note);
                return;
            }
            var x = e.GetPosition(this).X;
            var mode = IsLeftZone(x) ? DragMode.ResizingLeft :
                IsRightZone(x) ? DragMode.ResizingRight : DragMode.Moving;
            if (!note.IsSelected)
                owner.NotesSelectionManager.SelectSingleNote(note);

            var items = this.GetVisualAncestors().OfType<ItemsControl>().FirstOrDefault();
            var controls = items?.GetVisualDescendants().OfType<NoteControl>()
                .Where(c => c.DataContext is NoteViewModel)
                .ToDictionary(c => (NoteViewModel)c.DataContext!) ?? new Dictionary<NoteViewModel, NoteControl>();
            _editedNotes = owner.NotesSelectionManager.SelectedNotes.Select(n =>
            {
                controls.TryGetValue(n, out var control);
                return (n, n.X, n.Row, n.Width, control, control?.RenderTransform);
            }).ToArray();

            _canvas = canvas;
            _dragNote = note;
            _dragMode = mode;
            _dragOwner = owner;
            owner.BeginNotesDrag();
            _dragStartCanvas = e.GetPosition(canvas);
            _startLeft = _previewLeft = note.X;
            _startTop = _previewTop = note.Y;
            _startWidth = _previewWidth = note.Width;
            _originalTransform = RenderTransform;
            _pointerMoved = false;
            _pointer = e.Pointer;
            e.Pointer.Capture(this);
            Cursor = new Cursor(mode == DragMode.Moving ? StandardCursorType.SizeAll : StandardCursorType.SizeWestEast);
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_dragMode == DragMode.None)
            {
                Cursor = new Cursor(GetHoverCursorType(e.GetPosition(this).X, e.KeyModifiers));
                return;
            }
            if (!ReferenceEquals(e.Pointer, _pointer))
                return;

            if (_dragMode == DragMode.ChangingVelocity)
            {
                UpdateVelocity(e);
                e.Handled = true;
                return;
            }

            if (_canvas == null)
                return;
            ApplyDrag(e.GetPosition(_canvas), e.KeyModifiers);
            e.Handled = true;
        }

        private void ApplyDrag(Point point, KeyModifiers modifiers)
        {
            if (_dragNote?.PianoRollOperations is not MainWindowViewModel owner)
                return;
            var dx = point.X - _dragStartCanvas.X;
            _pointerMoved |= point != _dragStartCanvas;
            double Snap(double value) => modifiers.HasFlag(KeyModifiers.Shift)
                ? Math.Max(0, value) : owner.SnapX(Math.Max(0, value), out _);
            var left = _previewLeft;
            var top = _previewTop;
            var width = _previewWidth;
            switch (_dragMode)
            {
                case DragMode.ResizingLeft:
                    left = Snap(_startLeft + dx);
                    width = _startLeft + _startWidth - left;
                    break;
                case DragMode.ResizingRight:
                    width = Snap(_startLeft + _startWidth + dx) - _startLeft;
                    break;
                case DragMode.Moving:
                    left = Snap(_startLeft + dx);
                    var row = Math.Clamp((int)Math.Round((_startTop + point.Y - _dragStartCanvas.Y) /
                        PianoRollCoordinates.RowHeight), 0, PianoRollCoordinates.TotalRows - 1);
                    if (_editedNotes is { Length: > 1 })
                    {
                        var minimumLeft = _startLeft - _editedNotes.Min(n => n.Left);
                        var maximumLeft = _startLeft + Math.Max(0,
                            owner.ProjectWidth - _editedNotes.Max(n => n.Left + n.Width));
                        if (left < minimumLeft)
                        {
                            left = minimumLeft;
                            if (owner.IsSnappingEnabled && !modifiers.HasFlag(KeyModifiers.Shift))
                            {
                                var minimumTime = owner.XToTime(minimumLeft, TimeType.Metric);
                                left = Math.Min(_startLeft, owner.TimeToX(minimumTime.Round(
                                    TimeSpanRoundingPolicy.RoundUp, (MidiTimeSpan)0, owner.GridStepSize, owner.TempoMap)));
                            }
                        }
                        else if (left > maximumLeft)
                        {
                            left = maximumLeft;
                            if (owner.IsSnappingEnabled && !modifiers.HasFlag(KeyModifiers.Shift))
                            {
                                var maximumTime = owner.XToTime(maximumLeft, TimeType.Metric);
                                left = Math.Max(_startLeft, owner.TimeToX(maximumTime.Round(
                                    TimeSpanRoundingPolicy.RoundDown, (MidiTimeSpan)0, owner.GridStepSize, owner.TempoMap)));
                            }
                        }
                        var startRow = (int)(_startTop / PianoRollCoordinates.RowHeight);
                        var rowDelta = Math.Clamp(row - startRow, -_editedNotes.Min(n => n.Row),
                            PianoRollCoordinates.TotalRows - 1 - _editedNotes.Max(n => n.Row));
                        row = startRow + rowDelta;
                    }
                    top = row * PianoRollCoordinates.RowHeight;
                    break;
            }
            // Rejected candidates must not replace the last accepted geometry or snap.
            var minimumWidth = _dragMode == DragMode.Moving ? 1 :
                Math.Min(_startWidth, PianoRollCoordinates.MinNoteWidth);
            if (!double.IsFinite(left) || !double.IsFinite(width) || width < minimumWidth)
                return;
            if (_dragMode != DragMode.Moving && !CanResizeEditedNotes(left - _startLeft, width - _startWidth))
                return;
            if ((_previewTop == 0) != (top == 0))
                InvalidateVisual();
            _previewLeft = left;
            _previewTop = top;
            _previewWidth = width;
            SetCurrentValue(WidthProperty, width);
            RenderTransform = new TranslateTransform(left - _startLeft, top - _startTop);
            if (_editedNotes != null)
            {
                foreach (var item in _editedNotes)
                {
                    if (item.Control == null || item.Control == this)
                        continue;

                    if (_dragMode != DragMode.Moving)
                        item.Control.SetCurrentValue(WidthProperty, item.Width + width - _startWidth);

                    item.Control.RenderTransform = new TranslateTransform(left - _startLeft, top - _startTop);
                }
            }
        }

        private bool CanResizeEditedNotes(double leftDelta, double widthDelta)
        {
            if (_editedNotes == null)
                return true;

            foreach (var item in _editedNotes)
            {
                var left = item.Left + leftDelta;
                var width = item.Width + widthDelta;
                if (!double.IsFinite(left) || left < 0 || width < Math.Min(item.Width, PianoRollCoordinates.MinNoteWidth))
                    return false;
            }

            return true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (_dragMode == DragMode.None || !ReferenceEquals(e.Pointer, _pointer))
                return;

            if (_dragMode == DragMode.ChangingVelocity)
            {
                UpdateVelocity(e);
                CommitVelocity();
                e.Handled = true;
                return;
            }

            try
            {
                if (_canvas != null && (_pointerMoved || e.GetPosition(_canvas) != _dragStartCanvas))
                    ApplyDrag(e.GetPosition(_canvas), e.KeyModifiers);
                var note = _dragNote!;
                if (note.PianoRollOperations is MainWindowViewModel owner &&
                    owner.Notes.NotesForUi.Contains(note))
                {
                    if (!_pointerMoved)
                        owner.NotesSelectionManager.SelectSingleNote(note);
                    else if (_dragMode == DragMode.Moving && _editedNotes != null)
                    {
                        var dx = _previewLeft - _startLeft;
                        var rowDelta = (int)((_previewTop - _startTop) / PianoRollCoordinates.RowHeight);
                        if (dx != 0 || rowDelta != 0)
                        {
                            var items = GetEditedNotesInPianoRoll(owner);
                            owner.ChangeNotes(items.Keys, n =>
                            {
                                var item = items[n];
                                n.Time = owner.XToTime(item.Left + dx, TimeType.Metric);
                                n.Length = owner.WidthToLength(item.Left + dx, item.Width, TimeType.Metric);
                                n.Row = item.Row + rowDelta;
                                return true;
                            });
                        }
                    }
                    else if (_editedNotes != null)
                    {
                        var leftDelta = _previewLeft - _startLeft;
                        var widthDelta = _previewWidth - _startWidth;
                        if (leftDelta != 0 || widthDelta != 0)
                        {
                            var items = GetEditedNotesInPianoRoll(owner);
                            owner.ChangeNotes(items.Keys, n =>
                            {
                                var item = items[n];
                                n.Time = owner.XToTime(item.Left + leftDelta, TimeType.Metric);
                                n.Length = owner.WidthToLength(item.Left + leftDelta, item.Width + widthDelta, TimeType.Metric);
                                return true;
                            });
                        }
                    }
                }
            }
            finally
            {
                EndDrag();
            }
            e.Handled = true;
        }

        private Dictionary<NoteViewModel, (NoteViewModel Note, double Left, int Row, double Width, NoteControl? Control, ITransform? Transform)> GetEditedNotesInPianoRoll(MainWindowViewModel owner)
        {
            return _editedNotes!
                .Where(item => owner.Notes.NotesForUi.Contains(item.Note))
                .ToDictionary(item => item.Note);
        }

        private void EndDrag()
        {
            if (_dragMode == DragMode.None)
                return;
            if (_dragMode == DragMode.ChangingVelocity)
                EndVelocityChanging();

            _dragMode = DragMode.None;
            InvalidateVisual();
            RenderTransform = _originalTransform;
            if (_editedNotes != null)
            {
                foreach (var item in _editedNotes)
                {
                    if (item.Control != null && item.Control != this &&
                        ReferenceEquals(item.Control.DataContext, item.Note))
                    {
                        item.Control.RenderTransform = item.Transform;
                        item.Control.SetCurrentValue(WidthProperty, item.Note.Width);
                    }
                }
                _editedNotes = null;
            }
            SetCurrentValue(WidthProperty, (DataContext as NoteViewModel)?.Width ?? _startWidth);
            _dragNote = null;
            _dragOwner?.EndNotesDrag();
            _dragOwner = null;
            _canvas = null;
            var pointer = _pointer;
            _pointer = null;
            if (ReferenceEquals(pointer?.Captured, this))
                pointer.Capture(null);
            Cursor = null;
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            EndDrag();
            base.OnPointerCaptureLost(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _dragMode != DragMode.None)
            {
                EndDrag();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            EndDrag();
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            if (change.Property == DataContextProperty)
                EndDrag();
            base.OnPropertyChanged(change);
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            if (_dragMode == DragMode.None)
                Cursor = null;
            base.OnPointerExited(e);
        }

        private void StartVelocityChanging(NoteViewModel note, MainWindowViewModel owner, PointerPressedEventArgs e)
        {
            _velocityDragRoot = (Visual?)OverlayLayer.GetOverlayLayer(this) ?? TopLevel.GetTopLevel(this);
            if (_velocityDragRoot == null)
                return;

            var position = e.GetPosition(_velocityDragRoot);
            _dragNote = note;
            _dragMode = DragMode.ChangingVelocity;
            _dragOwner = owner;
            owner.BeginNotesDrag();
            _startVelocity = _previewVelocity = note.Velocity;
            _velocityDragStartY = position.Y;
            _originalTransform = RenderTransform;
            _pointer = e.Pointer;

            if (_velocityDragRoot is OverlayLayer overlayLayer)
            {
                _velocityEditor = new VelocityEditor { Velocity = _startVelocity };
                Canvas.SetLeft(_velocityEditor, position.X - VelocityEditor.ThumbCenterX);
                Canvas.SetTop(_velocityEditor, position.Y - VelocityEditor.GetThumbCenterY(_startVelocity));
                overlayLayer.Children.Add(_velocityEditor);
            }

            e.Pointer.Capture(this);
            Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
        }

        private void UpdateVelocity(PointerEventArgs e)
        {
            if (_dragNote == null || _velocityDragRoot == null)
                return;

            var velocitySteps = (_velocityDragStartY - e.GetPosition(_velocityDragRoot).Y) / VelocityEditor.PixelsPerVelocityStep;
            var velocity = (SevenBitNumber)Math.Clamp(
                (int)Math.Round(_startVelocity + velocitySteps),
                SevenBitNumber.MinValue,
                SevenBitNumber.MaxValue);

            _previewVelocity = velocity;
            _dragNote.Velocity = velocity;

            if (_velocityEditor != null)
                _velocityEditor.Velocity = velocity;
        }

        private void CommitVelocity()
        {
            var note = _dragNote;
            var velocity = _previewVelocity;
            var velocityChanged = velocity != _startVelocity;

            EndDrag();

            if (!velocityChanged ||
                note?.PianoRollOperations is not MainWindowViewModel owner ||
                !owner.Notes.NotesForUi.Contains(note))
                return;

            owner.ChangeNote(note, n =>
            {
                n.Velocity = velocity;
                return true;
            });
        }

        private void EndVelocityChanging()
        {
            // The preview velocity is either discarded or committed by the caller after the drag ends.
            if (_dragNote != null)
                _dragNote.Velocity = _startVelocity;

            if (_velocityEditor?.Parent is OverlayLayer overlayLayer)
                overlayLayer.Children.Remove(_velocityEditor);

            _velocityEditor = null;
            _velocityDragRoot = null;
        }

        private StandardCursorType GetHoverCursorType(double x, KeyModifiers keyModifiers)
        {
            if (keyModifiers.HasFlag(KeyModifiers.Alt))
                return StandardCursorType.SizeNorthSouth;

            return IsLeftZone(x) || IsRightZone(x)
                ? StandardCursorType.SizeWestEast
                : StandardCursorType.SizeAll;
        }

        private double SafeZoomX => double.IsFinite(ZoomLevelX) && ZoomLevelX > 0 ? ZoomLevelX : 1;
        private bool IsLeftZone(double x) => x <= 5 / SafeZoomX;
        private bool IsRightZone(double x) => x >= Bounds.Width - 5 / SafeZoomX;

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var width = Bounds.Width;
            var height = Bounds.Height;
            var borderX = Math.Min(width, 2 / SafeZoomX);
            var zoomY = double.IsFinite(ZoomLevelY) && ZoomLevelY > 0 ? ZoomLevelY : 1;
            var borderY = Math.Min(height, 2 / zoomY);
            var fill = IsSelected ? SelectedFill ?? Fill : Fill;
            if (fill != null)
                context.FillRectangle(fill, new Rect(Bounds.Size));

            // The ruler divider already forms the top edge of the first row.
            var noteY = _dragMode is DragMode.None or DragMode.ChangingVelocity ? NoteY : _previewTop;
            if (noteY != 0)
                context.FillRectangle(BorderBrush, new Rect(0, 0, width, borderY));
            context.FillRectangle(BorderBrush, new Rect(0, height - borderY, width, borderY));
            context.FillRectangle(BorderBrush, new Rect(0, 0, borderX, height));
            context.FillRectangle(BorderBrush, new Rect(width - borderX, 0, borderX, height));
        }
    }
}
