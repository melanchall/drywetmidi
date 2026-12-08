using Avalonia.Data.Converters;
using Avalonia.Media;
using Melanchall.DryWetMidi.Common;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class VelocityToBrushConverter : IValueConverter
    {
        // Caches 128 solid brushes for each unique pair of [LowColor + HighColor]
        private readonly Dictionary<(Color, Color), SolidColorBrush[]> _brushCache = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            // 1. Safely extract Velocity
            if (value is not SevenBitNumber velocity)
                return Brushes.Transparent;

            // 2. Define default cold and hot colors
            Color lowColor = Color.Parse("#1A5F7A");  // Cold Deep Blue
            Color highColor = Color.Parse("#FF6000"); // Flame Orange

            // 3. Parse custom color pairs from XAML parameter if provided
            if (parameter != null)
            {
                string paramStr = parameter.ToString() ?? "";
                string[] parts = paramStr.Split(',');

                if (parts.Length == 2)
                {
                    try
                    {
                        lowColor = Color.Parse(parts[0].Trim());
                        highColor = Color.Parse(parts[1].Trim());
                    }
                    catch
                    {
                        // Fallback to defaults if string parsing fails
                    }
                }
            }

            var key = (lowColor, highColor);

            // 4. Generate the 128-step gradient array if not cached
            if (!_brushCache.TryGetValue(key, out var brushes))
            {
                brushes = new SolidColorBrush[128];

                for (int i = 0; i < 128; i++)
                {
                    double t = i / 127.0; // Normalized factor [0.0 ... 1.0]

                    // Linear RGB Interpolation (Lerp) formula: A + t * (B - A)
                    byte r = (byte)(lowColor.R + t * (highColor.R - lowColor.R));
                    byte g = (byte)(lowColor.G + t * (highColor.G - lowColor.G));
                    byte b = (byte)(lowColor.B + t * (highColor.B - lowColor.B));
                    byte a = (byte)(lowColor.A + t * (highColor.A - lowColor.A));

                    var interpolatedColor = Color.FromArgb(a, r, g, b);
                    brushes[i] = new SolidColorBrush(interpolatedColor);
                }

                _brushCache[key] = brushes;
            }

            // 5. Zero allocations return
            return brushes[velocity];
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
