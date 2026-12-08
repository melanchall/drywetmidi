using Avalonia.Data.Converters;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Globalization;

namespace Melanchall.DryWetMidi.PianoRoll
{
    internal class GridStepSizeToDisplayTextConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is ITimeSpan timeSpan)
                return GridStepSizesInfo.StepSizesToDisplayNamesFlat.TryGetValue(timeSpan, out var displayName) ? displayName : timeSpan.ToString();

            return value?.ToString();
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
