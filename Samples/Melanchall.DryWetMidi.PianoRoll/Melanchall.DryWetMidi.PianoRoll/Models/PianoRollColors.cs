using Avalonia.Media;
using Avalonia.Media.Immutable;
using System.Collections.Generic;

namespace Melanchall.DryWetMidi.PianoRoll
{
    /// <summary>
    /// Colors shared by the piano keyboard and the piano roll.
    /// </summary>
    public static class PianoRollColors
    {
        public const double BorderLightnessFactor = 0.75;

        public static readonly Color DryWetMidiBlueColor = Color.Parse("#5295D0");
        public static readonly Color NaturalKeyColor = Color.Parse("#FAF7F0");
        public static readonly Color SharpKeyRowColor = Color.Parse("#E0E0E0");

        private static readonly Dictionary<Color, IImmutableSolidColorBrush> BorderBrushesCache = new();

        /// <summary>
        /// Returns a slightly darker version of the specified color, keeping its hue and saturation.
        /// </summary>
        public static Color GetBorderColor(Color color)
        {
            var hslColor = color.ToHsl();
            return HslColor.ToRgb(hslColor.H, hslColor.S, hslColor.L * BorderLightnessFactor, hslColor.A);
        }

        /// <summary>
        /// Returns a cached brush of the border color for the specified color.
        /// </summary>
        public static IImmutableSolidColorBrush GetBorderBrush(Color color)
        {
            if (BorderBrushesCache.TryGetValue(color, out var brush))
                return brush;

            brush = new ImmutableSolidColorBrush(GetBorderColor(color));
            BorderBrushesCache[color] = brush;
            return brush;
        }
    }
}
