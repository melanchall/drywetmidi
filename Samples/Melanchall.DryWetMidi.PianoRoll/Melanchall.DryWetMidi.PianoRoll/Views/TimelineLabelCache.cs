using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Melanchall.DryWetMidi.Interaction;

namespace Melanchall.DryWetMidi.PianoRoll
{
    internal sealed class TimelineLabelCache
    {
        private const int Capacity = 512;
        private readonly Dictionary<long, FormattedText> _labels = new();

        internal void Clear() => _labels.Clear();

        internal FormattedText Get(TimelineTicks.Tick tick, MainWindowViewModel vm,
            FontFamily fontFamily, IBrush brush)
        {
            if (_labels.TryGetValue(tick.Index, out var label))
                return label;
            if (_labels.Count >= Capacity)
                _labels.Clear();
            var text = vm.TimeType == TimeType.Metric
                ? ((TimeSpan)TimeConverter.ConvertTo<MetricTimeSpan>(tick.Time, vm.TempoMap)).ToString()
                : tick.Index.ToString(CultureInfo.InvariantCulture);
            label = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(fontFamily, weight: FontWeight.Bold), 14, brush);
            _labels.Add(tick.Index, label);
            return label;
        }
    }
}
