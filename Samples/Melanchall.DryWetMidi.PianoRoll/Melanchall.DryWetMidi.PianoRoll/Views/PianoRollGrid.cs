using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System.ComponentModel;
using Avalonia.VisualTree;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public class PianoRollGrid : Control
    {
        public static readonly StyledProperty<PianoRollGridSteps?> GridStepsProperty =
            AvaloniaProperty.Register<PianoRollGrid, PianoRollGridSteps?>(nameof(GridSteps), null);

        public static readonly StyledProperty<double> ZoomLevelProperty =
            AvaloniaProperty.Register<PianoRollGrid, double>(nameof(ZoomLevel), 1.0);

        public static readonly StyledProperty<double> VisibleStartProperty =
            AvaloniaProperty.Register<PianoRollGrid, double>(nameof(VisibleStart));

        public static readonly StyledProperty<double> VisibleEndProperty =
            AvaloniaProperty.Register<PianoRollGrid, double>(nameof(VisibleEnd), double.NaN);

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

        private MainWindowViewModel? _observedModel;

        public static readonly StyledProperty<int> TimeSignatureNumeratorProperty =
            AvaloniaProperty.Register<PianoRollGrid, int>(nameof(TimeSignatureNumerator), 4);

        public static readonly StyledProperty<int> TimeSignatureDenominatorProperty =
            AvaloniaProperty.Register<PianoRollGrid, int>(nameof(TimeSignatureDenominator), 4);

        public static readonly StyledProperty<int> TempoBpmProperty =
            AvaloniaProperty.Register<PianoRollGrid, int>(nameof(TempoBpm), 120);

        public static readonly StyledProperty<IBrush> MainTicksBrushProperty =
            AvaloniaProperty.Register<PianoRollGrid, IBrush>(nameof(MainTicksBrush), Brushes.Black);

        public static readonly StyledProperty<IBrush> SubTicksBrushProperty =
            AvaloniaProperty.Register<PianoRollGrid, IBrush>(nameof(SubTicksBrush), Brushes.Black);

        public static readonly StyledProperty<IBrush> SubSubTicksBrushProperty =
            AvaloniaProperty.Register<PianoRollGrid, IBrush>(nameof(SubSubTicksBrush), Brushes.Black);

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

        static PianoRollGrid()
        {
            AffectsRender<PianoRollGrid>(
                GridStepsProperty,
                ZoomLevelProperty,
                VisibleStartProperty,
                VisibleEndProperty,
                DataContextProperty,
                TimeSignatureNumeratorProperty,
                TimeSignatureDenominatorProperty,
                TempoBpmProperty,
                BoundsProperty,
                MainTicksBrushProperty,
                SubTicksBrushProperty,
                SubSubTicksBrushProperty);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ObserveModel(DataContext as MainWindowViewModel);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            ObserveModel(null);
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == DataContextProperty && this.IsAttachedToVisualTree())
                ObserveModel(DataContext as MainWindowViewModel);
        }

        private void ObserveModel(MainWindowViewModel? model)
        {
            if (_observedModel != null)
                _observedModel.PropertyChanged -= ModelPropertyChanged;
            _observedModel = model;
            if (_observedModel != null)
                _observedModel.PropertyChanged += ModelPropertyChanged;
        }

        private void ModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is null or "" or nameof(MainWindowViewModel.TempoMap)
                or nameof(MainWindowViewModel.TempoBpm) or nameof(MainWindowViewModel.TimeType)
                or nameof(MainWindowViewModel.TimeSignatureNumerator)
                or nameof(MainWindowViewModel.TimeSignatureDenominator))
                InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
            if (GridSteps == null || DataContext is not MainWindowViewModel vm ||
                !TimelineTicks.TryGetViewport(VisibleStart, VisibleEnd, Bounds.Width, ZoomLevel, out var left, out var right))
                return;

            var steps = new[] { GridSteps.StepLength, GridSteps.DivisionLength, GridSteps.BlockLength };
            var pens = new[]
            {
                new Pen(SubSubTicksBrush, 1 / ZoomLevel),
                new Pen(SubTicksBrush, 1 / ZoomLevel),
                new Pen(MainTicksBrush, 3 / ZoomLevel)
            };
            using (context.PushClip(new Rect(left, 0, right - left, Bounds.Height)))
            {
                for (var layer = 0; layer < steps.Length; layer++)
                    foreach (var tick in TimelineTicks.Enumerate(vm, steps[layer],
                        System.Math.Max(0, left - 2 / ZoomLevel), right + 2 / ZoomLevel, ZoomLevel))
                        context.DrawLine(pens[layer], new Point(tick.X, 0), new Point(tick.X, Bounds.Height));
            }
        }
    }
}
