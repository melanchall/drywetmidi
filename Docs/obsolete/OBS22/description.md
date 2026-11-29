`BarBeatUtilities` class has been renamed to [`BarBeatTimeSpanUtilities`](xref:Melanchall.DryWetMidi.Interaction.BarBeatTimeSpanUtilities) to match the name of the [`BarBeatTicksTimeSpan`](xref:Melanchall.DryWetMidi.Interaction.BarBeatTicksTimeSpan) and [`BarBeatFractionTimeSpan`](xref:Melanchall.DryWetMidi.Interaction.BarBeatFractionTimeSpan) classes it works with. Methods of the class are the same, so you just need to change the class name:

```csharp
var barLength = BarBeatTimeSpanUtilities.GetBarLength(0, tempoMap);
var beatLength = BarBeatTimeSpanUtilities.GetBeatLength(0, tempoMap);
```

The old class is kept in the library only to report its replacement at compile time. Any usage of it causes a compilation error.
