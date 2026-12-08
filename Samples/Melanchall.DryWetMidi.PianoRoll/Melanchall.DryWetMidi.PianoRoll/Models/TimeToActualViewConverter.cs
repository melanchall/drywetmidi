using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class TimeToActualViewConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values == null ||values.Count < 2)
                return null;

            if (values[0] == AvaloniaProperty.UnsetValue || values[1] == AvaloniaProperty.UnsetValue)
                return BindingOperations.DoNothing;

            var time = values[0] as ITimeSpan;
            var viewModel = values[1] as MainWindowViewModel;

            if (time == null || viewModel == null)
                return null;

            return viewModel.TimeType switch
            {
                TimeType.Metric => TimeConverter.ConvertTo<MetricTimeSpan>(time, viewModel.TempoMap),
                TimeType.Musical => TimeConverter.ConvertTo<MusicalTimeSpan>(time, viewModel.TempoMap),
                TimeType.BarBeatTicks => TimeConverter.ConvertTo<BarBeatTicksTimeSpan>(time, viewModel.TempoMap),
                TimeType.BarBeatFraction => TimeConverter.ConvertTo<BarBeatFractionTimeSpan>(time, viewModel.TempoMap),
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }
}
