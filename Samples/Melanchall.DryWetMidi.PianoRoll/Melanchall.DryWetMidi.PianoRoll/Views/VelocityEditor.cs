using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Melanchall.DryWetMidi.Common;
using System.Globalization;

namespace Melanchall.DryWetMidi.PianoRoll
{
    /// <summary>
    /// Vertical slider with a velocity label shown while a note's velocity is being changed.
    /// </summary>
    public sealed class VelocityEditor : Border
    {
        private sealed class VelocitySlider : Control
        {
            public static readonly StyledProperty<SevenBitNumber> VelocityProperty =
                AvaloniaProperty.Register<VelocitySlider, SevenBitNumber>(nameof(Velocity));

            private static readonly IBrush RailBrush = new SolidColorBrush(Color.Parse("#3E3E42"));
            private static readonly IBrush ValueBrush = new SolidColorBrush(Color.Parse("#5295D0"));
            private static readonly IBrush ThumbBrush = new SolidColorBrush(Color.Parse("#E0E0E0"));

            static VelocitySlider()
            {
                AffectsRender<VelocitySlider>(VelocityProperty);
            }

            public VelocitySlider()
            {
                Width = ThumbSize;
                Height = SliderHeight;
            }

            public SevenBitNumber Velocity
            {
                get => GetValue(VelocityProperty);
                set => SetValue(VelocityProperty, value);
            }

            public override void Render(DrawingContext context)
            {
                base.Render(context);

                var railLeft = (ThumbSize - RailWidth) / 2;
                var railTop = ThumbSize / 2;
                var railBottom = SliderHeight - ThumbSize / 2;
                var thumbCenterY = GetSliderThumbCenterY(Velocity);

                context.FillRectangle(RailBrush, new Rect(railLeft, railTop, RailWidth, railBottom - railTop), (float)(RailWidth / 2));
                context.FillRectangle(ValueBrush, new Rect(railLeft, thumbCenterY, RailWidth, railBottom - thumbCenterY), (float)(RailWidth / 2));
                context.DrawEllipse(ThumbBrush, null, new Point(ThumbSize / 2, thumbCenterY), ThumbSize / 2, ThumbSize / 2);
            }
        }

        public const double PixelsPerVelocityStep = 1.5;
        public const double EditorWidth = 48;
        public const double ThumbCenterX = EditorWidth / 2;

        private const double ThumbSize = 12;
        private const double RailWidth = 4;
        private const double EditorBorderThickness = 1;
        private const double EditorPadding = 8;
        private const int MaxVelocity = 127;
        private const double SliderHeight = ThumbSize + MaxVelocity * PixelsPerVelocityStep;

        private readonly VelocitySlider _slider = new() { HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock _label = new()
        {
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.Parse("#D4D4D4")),
        };

        public VelocityEditor()
        {
            Width = EditorWidth;
            Padding = new Thickness(0, EditorPadding);
            BorderThickness = new Thickness(EditorBorderThickness);
            BorderBrush = new SolidColorBrush(Color.Parse("#303030"));
            Background = new SolidColorBrush(Color.Parse("#262626"));
            CornerRadius = new CornerRadius(6);
            IsHitTestVisible = false;
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    _slider,
                    _label,
                },
            };

            UpdateVelocity(SevenBitNumber.MinValue);
        }

        public SevenBitNumber Velocity
        {
            get => _slider.Velocity;
            set => UpdateVelocity(value);
        }

        public string VelocityText => _label.Text ?? string.Empty;

        /// <summary>
        /// Gets the distance from the editor's top edge to the slider thumb's center for the specified velocity.
        /// </summary>
        public static double GetThumbCenterY(SevenBitNumber velocity) =>
            EditorBorderThickness + EditorPadding + GetSliderThumbCenterY(velocity);

        private static double GetSliderThumbCenterY(SevenBitNumber velocity) =>
            ThumbSize / 2 + (MaxVelocity - velocity) * PixelsPerVelocityStep;

        private void UpdateVelocity(SevenBitNumber velocity)
        {
            _slider.Velocity = velocity;
            _label.Text = ((int)velocity).ToString(CultureInfo.InvariantCulture);
        }
    }
}
