using Avalonia.Data.Converters;
using Avalonia.Media;
using Melanchall.DryWetMidi.Common;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Melanchall.DryWetMidi.PianoRoll
{
    /// <summary>
    /// Converts a note velocity to a brush of a single hue whose saturation grows with the velocity.
    /// </summary>
    /// <remarks>
    /// The converter parameter is the base color (for example, <c>#5295D0</c>). Its hue and lightness
    /// are preserved; the minimum velocity gets a slightly desaturated (but not gray) color and the
    /// maximum velocity gets the fully saturated one.
    /// </remarks>
    public sealed class VelocityToBrushConverter : IValueConverter
    {
        public const double MinSaturation = 0.35;
        public const double MaxSaturation = 1.0;

        private static readonly Color DefaultBaseColor = Color.Parse("#5295D0");

        private readonly Dictionary<Color, SolidColorBrush[]> _brushesCache = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not SevenBitNumber velocity)
                return Brushes.Transparent;

            var baseColor = parameter is string colorString && Color.TryParse(colorString, out var parsedColor)
                ? parsedColor
                : parameter as Color? ?? DefaultBaseColor;

            return GetBrushes(baseColor)[velocity];
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        public static Color GetColor(Color baseColor, SevenBitNumber velocity)
        {
            var hslColor = baseColor.ToHsl();
            var saturation = MinSaturation + (MaxSaturation - MinSaturation) * velocity / SevenBitNumber.MaxValue;
            return HslColor.ToRgb(hslColor.H, saturation, hslColor.L, hslColor.A);
        }

        private SolidColorBrush[] GetBrushes(Color baseColor)
        {
            if (_brushesCache.TryGetValue(baseColor, out var brushes))
                return brushes;

            brushes = new SolidColorBrush[SevenBitNumber.MaxValue + 1];

            for (var velocity = 0; velocity < brushes.Length; velocity++)
            {
                brushes[velocity] = new SolidColorBrush(GetColor(baseColor, (SevenBitNumber)velocity));
            }

            _brushesCache[baseColor] = brushes;
            return brushes;
        }
    }
}
