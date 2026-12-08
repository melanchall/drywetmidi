using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class LengthToActualViewConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values == null || values.Count < 3)
                return null;

            if (values[0] == AvaloniaProperty.UnsetValue || values[1] == AvaloniaProperty.UnsetValue || values[2] == AvaloniaProperty.UnsetValue)
                return BindingOperations.DoNothing;

            var time = values[0] as ITimeSpan;
            var length = values[1] as ITimeSpan;
            var viewModel = values[2] as MainWindowViewModel;

            if (time == null || length == null || viewModel == null)
                return null;

            return viewModel.TimeType switch
            {
                TimeType.Metric => LengthConverter.ConvertTo<MetricTimeSpan>(length, time, viewModel.TempoMap),
                TimeType.Musical => LengthConverter.ConvertTo<MusicalTimeSpan>(length, time, viewModel.TempoMap),
                TimeType.BarBeatTicks => LengthConverter.ConvertTo<BarBeatTicksTimeSpan>(length, time, viewModel.TempoMap),
                TimeType.BarBeatFraction => LengthConverter.ConvertTo<BarBeatFractionTimeSpan>(length, time, viewModel.TempoMap),
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }
}