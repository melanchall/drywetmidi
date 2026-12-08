using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.ComponentModel;
using Avalonia.VisualTree;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public class PianoRollRuler : Control
    {
        public static readonly StyledProperty<PianoRollGridSteps?> GridStepsProperty =
            AvaloniaProperty.Register<PianoRollRuler, PianoRollGridSteps?>(nameof(GridSteps), null);

        public static readonly StyledProperty<double> ZoomLevelProperty =
            AvaloniaProperty.Register<PianoRollRuler, double>(nameof(ZoomLevel), 1.0);

        public static readonly StyledProperty<double> VisibleStartProperty =
            AvaloniaProperty.Register<PianoRollRuler, double>(nameof(VisibleStart));

        public static readonly StyledProperty<double> VisibleEndProperty =
            AvaloniaProperty.Register<PianoRollRuler, double>(nameof(VisibleEnd), double.NaN);

        public static readonly StyledProperty<int> TimeSignatureNumeratorProperty =
            AvaloniaProperty.Register<PianoRollRuler, int>(nameof(TimeSignatureNumerator), 4);

        public static readonly StyledProperty<int> TimeSignatureDenominatorProperty =
            AvaloniaProperty.Register<PianoRollRuler, int>(nameof(TimeSignatureDenominator), 4);

        public static readonly StyledProperty<int> TempoBpmProperty =
            AvaloniaProperty.Register<PianoRollRuler, int>(nameof(TempoBpm), 120);

        public static readonly StyledProperty<IBrush> BackgroundProperty =
            AvaloniaProperty.Register<PianoRollRuler, IBrush>(nameof(Background), Brushes.Black);

        public static readonly StyledProperty<IBrush> MainTicksBrushProperty =
            AvaloniaProperty.Register<PianoRollRuler, IBrush>(nameof(MainTicksBrush), Brushes.Black);

        public static readonly StyledProperty<IBrush> SubTicksBrushProperty =
            AvaloniaProperty.Register<PianoRollRuler, IBrush>(nameof(SubTicksBrush), Brushes.Black);

        public static readonly StyledProperty<IBrush> SubSubTicksBrushProperty =
            AvaloniaProperty.Register<PianoRollRuler, IBrush>(nameof(SubSubTicksBrush), Brushes.Black);

        public static readonly StyledProperty<IBrush> ForegroundBrushProperty =
            AvaloniaProperty.Register<PianoRollRuler, IBrush>(nameof(ForegroundBrush), Brushes.Black);

        public static readonly StyledProperty<FontFamily> FontFamilyProperty =
            AvaloniaProperty.Register<PianoRollRuler, FontFamily>(nameof(FontFamily), new FontFamily("Consolas"));

        public static readonly StyledProperty<double> StartTimeProperty =
            AvaloniaProperty.Register<PianoRollRuler, double>(nameof(StartTime), defaultValue: 0.0);

        public static readonly StyledProperty<double> EndTimeProperty =
            AvaloniaProperty.Register<PianoRollRuler, double>(nameof(EndTime), defaultValue: 0.0);

        public static readonly StyledProperty<double> StartXProperty =
            AvaloniaProperty.Register<PianoRollRuler, double>(nameof(StartX), defaultValue: 0.0);

        public static readonly StyledProperty<double> EndXProperty =
            AvaloniaProperty.Register<PianoRollRuler, double>(nameof(EndX), defaultValue: 0.0);

        private const double ResizeEdge = 5.0;

        private Point _startPoint;
        private double _originalStartX;
        private double _originalEndX;
        private bool _isDragging;
        private DragMode _currentMode = DragMode.None;
        private HitTestResult _activeEdge = HitTestResult.None;
        private IPointer? _capturedPointer;
        private DrawingGroup? _tickDrawing;
        private readonly TimelineLabelCache _labels = new();
        private MainWindowViewModel? _observedModel;
        private static readonly IBrush SelectionBrush = new SolidColorBrush(Color.Parse("#665295D0"));
        private static readonly IBrush SelectionEdgeBrush = new SolidColorBrush(Color.Parse("#CC5295D0"));

        private enum DragMode { None, Drawing, Resizing }
        private enum HitTestResult { None, LeftEdge, RightEdge }

        public double VisibleStart
        {
            get => GetValue(VisibleStartProperty);
            set => SetValue(VisibleStartProperty, value);
        }

        public double VisibleEnd
        {
            get => GetValue(VisibleEndProperty);
            set => SetValue(VisibleEndProperty, value);
        }

        public double StartTime
        {
            get => GetValue(StartTimeProperty);
            set => SetValue(StartTimeProperty, value);
        }

        public double EndTime
        {
            get => GetValue(EndTimeProperty);
            set => SetValue(EndTimeProperty, value);
        }

        public double StartX
        {
            get => GetValue(StartXProperty);
            set => SetValue(StartXProperty, value);
        }

        public double EndX
        {
            get => GetValue(EndXProperty);
            set => SetValue(EndXProperty, value);
        }

        public FontFamily FontFamily
        {
            get => GetValue(FontFamilyProperty);
            set => SetValue(FontFamilyProperty, value);
        }

        public IBrush ForegroundBrush
        {
            get => GetValue(ForegroundBrushProperty);
            set => SetValue(ForegroundBrushProperty, value);
        }

        public IBrush MainTicksBrush
        {
            get => GetValue(MainTicksBrushProperty);
            set => SetValue(MainTicksBrushProperty, value);
        }

        public IBrush SubTicksBrush
        {
            get => GetValue(SubTicksBrushProperty);
            set => SetValue(SubTicksBrushProperty, value);
        }

        public IBrush SubSubTicksBrush
        {
            get => GetValue(SubSubTicksBrushProperty);
            set => SetValue(SubSubTicksBrushProperty, value);
        }

        public IBrush Background
        {
            get => GetValue(BackgroundProperty);
            set => SetValue(BackgroundProperty, value);
        }

        public int TempoBpm
        {
            get => GetValue(TempoBpmProperty);
            set => SetValue(TempoBpmProperty, value);
        }

        public PianoRollGridSteps? GridSteps
        {
            get => GetValue(GridStepsProperty);
            set => SetValue(GridStepsProperty, value);
        }

        public double ZoomLevel
        {
            get => GetValue(ZoomLevelProperty);
            set => SetValue(ZoomLevelProperty, value);
        }

        public int TimeSignatureNumerator
        {
            get => GetValue(TimeSignatureNumeratorProperty);
            set => SetValue(TimeSignatureNumeratorProperty, value);
        }

        public int TimeSignatureDenominator
        {
            get => GetValue(TimeSignatureDenominatorProperty);
            set => SetValue(TimeSignatureDenominatorProperty, value);
        }

        static PianoRollRuler()
        {
            CursorProperty.OverrideDefaultValue<PianoRollRuler>(new Cursor(StandardCursorType.Ibeam));
            AffectsRender<PianoRollRuler>(GridStepsProperty, ZoomLevelProperty, BoundsProperty,
                VisibleStartProperty, VisibleEndProperty, DataContextProperty,
                TimeSignatureNumeratorProperty, TimeSignatureDenominatorProperty, TempoBpmProperty,
                BackgroundProperty, MainTicksBrushProperty, SubTicksBrushProperty,
                SubSubTicksBrushProperty, ForegroundBrushProperty, FontFamilyProperty,
                StartXProperty, EndXProperty, StartTimeProperty, EndTimeProperty);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ObserveModel(DataContext as MainWindowViewModel);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            ResetDrag();
            ObserveModel(null);
            InvalidateTicks(true);
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            var property = change.Property;
            if (property == DataContextProperty)
            {
                ResetDrag();
                if (this.IsAttachedToVisualTree())
                    ObserveModel(DataContext as MainWindowViewModel);
            }
            if (property == GridStepsProperty || property == ZoomLevelProperty ||
                property == BoundsProperty || property == VisibleStartProperty || property == VisibleEndProperty ||
                property == DataContextProperty || property == TimeSignatureNumeratorProperty ||
                property == TimeSignatureDenominatorProperty || property == TempoBpmProperty ||
                property == BackgroundProperty || property == MainTicksBrushProperty ||
                property == SubTicksBrushProperty || property == SubSubTicksBrushProperty ||
                property == ForegroundBrushProperty || property == FontFamilyProperty)
            {
                InvalidateTicks(property != VisibleStartProperty && property != VisibleEndProperty &&
                    property != BoundsProperty);
            }
        }

        private void ObserveModel(MainWindowViewModel? model)
        {
            if (_observedModel != null)
                _observedModel.PropertyChanged -= ModelPropertyChanged;
            _observedModel = model;
            if (_observedModel != null)
                _observedModel.PropertyChanged += ModelPropertyChanged;
            InvalidateTicks(true);
        }

        private void ModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is null or "" or nameof(MainWindowViewModel.TempoMap)
                or nameof(MainWindowViewModel.TempoBpm) or nameof(MainWindowViewModel.TimeType)
                or nameof(MainWindowViewModel.TimeSignatureNumerator)
                or nameof(MainWindowViewModel.TimeSignatureDenominator))
                InvalidateTicks(true);
        }

        private void InvalidateTicks(bool clearLabels)
        {
            _tickDrawing = null;
            if (clearLabels)
                _labels.Clear();
            InvalidateVisual();
        }

        private DrawingGroup CreateTickDrawing(MainWindowViewModel vm, double left, double right)
        {
            var drawing = new DrawingGroup();
            using var context = drawing.Open();
            var height = Bounds.Height;
            var steps = new[] { GridSteps!.StepLength, GridSteps.DivisionLength, GridSteps.BlockLength };
            var pens = new[]
            {
                new Pen(SubSubTicksBrush, 1 / ZoomLevel),
                new Pen(SubTicksBrush, 1 / ZoomLevel),
                new Pen(MainTicksBrush, 3 / ZoomLevel)
            };
            for (var layer = 0; layer < steps.Length; layer++)
                foreach (var tick in TimelineTicks.Enumerate(vm, steps[layer],
                    Math.Max(0, left - 2 / ZoomLevel), right + 2 / ZoomLevel, ZoomLevel))
                    context.DrawLine(pens[layer], new Point(tick.X, height - 10 - layer * 5),
                        new Point(tick.X, height));

            // Include offscreen centers whose labels may overlap the viewport edge.
            const double labelMargin = 160;
            var lastLabelRight = double.NegativeInfinity;
            foreach (var tick in TimelineTicks.Enumerate(vm, GridSteps.BlockLength,
                Math.Max(0, left - labelMargin / ZoomLevel), right + labelMargin / ZoomLevel,
                ZoomLevel, 35))
            {
                var label = _labels.Get(tick, vm, FontFamily, ForegroundBrush);
                var x = tick.X * ZoomLevel - label.Width / 2;
                if (x + label.Width < left * ZoomLevel || x > right * ZoomLevel ||
                    x < lastLabelRight + 4)
                    continue;
                using (context.PushTransform(Matrix.CreateScale(1 / ZoomLevel, 1)))
                    context.DrawText(label, new Point(x, 10));
                lastLabelRight = x + label.Width;
            }
            return drawing;
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (!TimelineTicks.TryGetViewport(VisibleStart, VisibleEnd, Bounds.Width, ZoomLevel, out var left, out var right))
                return;
            using (context.PushClip(new Rect(left, 0, right - left, Bounds.Height)))
            {
                context.FillRectangle(Background, new Rect(left, 0, right - left, Bounds.Height));
                if (GridSteps != null && DataContext is MainWindowViewModel vm)
                {
                    _tickDrawing ??= CreateTickDrawing(vm, left, right);
                    _tickDrawing.Draw(context);
                }
                if (double.IsFinite(StartX) && double.IsFinite(EndX) && EndX > StartX)
                {
                    context.FillRectangle(SelectionBrush, new Rect(StartX, 0, EndX - StartX, Bounds.Height));
                    var edgeWidth = Math.Min(3 / ZoomLevel, EndX - StartX);
                    context.FillRectangle(SelectionEdgeBrush, new Rect(StartX, 0, edgeWidth, Bounds.Height));
                    context.FillRectangle(SelectionEdgeBrush, new Rect(EndX - edgeWidth, 0, edgeWidth, Bounds.Height));
                }
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (_capturedPointer != null)
                return;

            if (DataContext is MainWindowViewModel && double.IsFinite(ZoomLevel) && ZoomLevel > 0 &&
                e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                _originalStartX = StartX;
                _originalEndX = EndX;
                _isDragging = true;
                Point currentPos = e.GetPosition(this);
                _startPoint = currentPos;

                e.Pointer.Capture(this);
                _capturedPointer = e.Pointer;

                // Check if user clicked an edge to resize
                _activeEdge = HitTestEdges(currentPos);

                if (_activeEdge != HitTestResult.None)
                {
                    _currentMode = DragMode.Resizing;
                }
                else
                {
                    _currentMode = DragMode.Drawing;
                    // Reset to a new single point if starting a new drawing draw
                    double clampedX = Math.Clamp(currentPos.X, 0, Bounds.Width);
                    StartX = SnapXCoordinate(clampedX, out _);
                    EndX = StartX;
                }

                InvalidateVisual();
            }
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_capturedPointer != null && e.Pointer != _capturedPointer)
                return;
            Point currentPos = e.GetPosition(this);

            if (_isDragging)
            {
                double clampedX = Math.Clamp(currentPos.X, 0, Bounds.Width);

                if (_currentMode == DragMode.Drawing)
                {
                    double startClampedX = Math.Clamp(_startPoint.X, 0, Bounds.Width);
                    StartX = SnapXCoordinate(Math.Min(startClampedX, clampedX), out _);
                    EndX = SnapXCoordinate(Math.Max(startClampedX, clampedX), out _);
                }
                else if (_currentMode == DragMode.Resizing)
                {
                    if (_activeEdge == HitTestResult.LeftEdge)
                    {
                        // Prevent left edge from sliding past right edge
                        StartX = SnapXCoordinate(Math.Min(clampedX, EndX), out _);
                    }
                    else if (_activeEdge == HitTestResult.RightEdge)
                    {
                        // Prevent right edge from sliding past left edge
                        EndX = SnapXCoordinate(Math.Max(clampedX, StartX), out _);
                    }
                }

                InvalidateVisual();
            }
            else
            {
                // Not dragging: dynamically update cursor style based on hover position
                HitTestResult hit = HitTestEdges(currentPos);
                UpdateCursor(hit);
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (_capturedPointer != null && e.Pointer != _capturedPointer)
                return;

            if (_isDragging)
            {
                ResetDrag(false);

                // Finalize cursor display for the current pointer position
                UpdateCursor(HitTestEdges(e.GetPosition(this)));
                InvalidateVisual();

                if (DataContext is not MainWindowViewModel vm)
                    return;
                if (EndX > StartX)
                {
                    var startTime = vm.XToTime(StartX);
                    var endTime = vm.XToTime(EndX);
                    vm.SetPlaybackRegion(startTime, endTime);
                }
                else
                {
                    vm.ClearPlaybackRegion();
                }
            }
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            if (_capturedPointer != null && e.Pointer != _capturedPointer)
                return;
            ResetDrag();
        }

        private void ResetDrag(bool cancel = true)
        {
            if (_isDragging && cancel)
            {
                StartX = _originalStartX;
                EndX = _originalEndX;
            }
            _isDragging = false;
            _currentMode = DragMode.None;
            _activeEdge = HitTestResult.None;
            var pointer = _capturedPointer;
            _capturedPointer = null;
            if (pointer?.Captured == this)
                pointer.Capture(null);
            Cursor = new Cursor(StandardCursorType.Ibeam);
        }

        private HitTestResult HitTestEdges(Point point)
        {
            // Only perform edge checks if a rectangle has actual width
            if (EndX - StartX <= 0 || !double.IsFinite(ZoomLevel) || ZoomLevel <= 0)
                return HitTestResult.None;

            // Check if pointer is near the left edge
            if (Math.Abs(point.X - StartX) <= ResizeEdge / ZoomLevel)
                return HitTestResult.LeftEdge;

            // Check if pointer is near the right edge
            if (Math.Abs(point.X - EndX) <= ResizeEdge / ZoomLevel)
                return HitTestResult.RightEdge;

            return HitTestResult.None;
        }

        private void UpdateCursor(HitTestResult hit)
        {
            Cursor = hit != HitTestResult.None
                ? new Cursor(StandardCursorType.SizeWestEast)
                : new Cursor(StandardCursorType.Ibeam);
        }

        private double SnapXCoordinate(double rawX, out ITimeSpan snappedTime)
        {
            snappedTime = null;

            if (DataContext is not MainWindowViewModel mainVm)
                return rawX;

            if (!mainVm.IsSnappingEnabled)
            {
                return rawX;
            }

            var stepSize = mainVm.GridStepSize;
            if (stepSize == null)
                return rawX;

            var stepX = mainVm.TimeToX(stepSize);
            if (!double.IsFinite(stepX) || stepX <= 0)
                return rawX;

            var snappedX = mainVm.SnapX(rawX, out snappedTime);
            return snappedX;
        }
    }
}
