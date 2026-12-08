using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class TimeTypeToDisplayTextConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is TimeType type)
            {
                // Здесь вы возвращаете любой красивый текст для каждого элемента
                return type switch
                {
                    TimeType.Metric => "Metric",
                    TimeType.Musical => "Musical",
                    TimeType.BarBeatTicks => "Bar/Beat/Ticks",
                    TimeType.BarBeatFraction => "Bar/Beat/Fraction",
                    _ => type.ToString()
                };
            }

            return value?.ToString();
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
