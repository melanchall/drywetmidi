---
uid: a_obj_splitting
---

# Objects splitting

With DryWetMIDI you can use methods of the [Splitter](xref:Melanchall.DryWetMidi.Tools.Splitter) class to split objects:

* [SplitObjectsByStep](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByStep*)
* [SplitObjectsByPartsNumber](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByPartsNumber*)
* [SplitObjectsByGrid](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByGrid*)
* [SplitObjectsAtDistance](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsAtDistance*)

Each method takes a collection of [timed objects](xref:Melanchall.DryWetMidi.Interaction.ITimedObject) or MIDI containers (like [file](xref:Melanchall.DryWetMidi.Core.MidiFile) or [track chunk](xref:Melanchall.DryWetMidi.Core.TrackChunk)) and splits objects within by the specified strategy. These methods are discussed in detail below.

Also please note that every class that implements [ILengthedObject](xref:Melanchall.DryWetMidi.Interaction.ILengthedObject) has [Split](xref:Melanchall.DryWetMidi.Interaction.ILengthedObject.Split*) method allowing to split an object at the specified time.

## SplitObjectsByStep

[SplitObjectsByStep](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByStep*) methods split each object by the specified step starting at the start of an object. For example, if step is `1` second, an object will be split at `1` second from its start, at `1` second from previous point of splitting (`2` seconds from the object's start), at `1` second from previous point of splitting (`3` seconds from the object's start) and so on. If an object's length is less than the specified step, the object will not be split and a copy of it will be returned.

You can try out the method in the [`Melanchall.DryWetMidi.PianoRoll`](../../samples/Piano-roll.md#by-step) sample app.

The image below illustrates splitting notes and chord by the same step:

![Split by step](images/Splitter/SplitByStep.png)

## SplitObjectsByPartsNumber

[SplitObjectsByPartsNumber](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByPartsNumber*) methods split each object into the specified number of parts of equal length. It is necessary to specify the `lengthType` argument to meet your expectations. For example, with metric type each part of an input object will last the same number of microseconds, while with musical type each part's length will represent the same fraction of the whole note's length. But the length of parts can be different in terms of MIDI ticks using different length types depending on the tempo map passed to the method.

You can try out the method in the [`Melanchall.DryWetMidi.PianoRoll`](../../samples/Piano-roll.md#by-number-of-parts) sample app.

The image below illustrates splitting notes and chord into `4` parts:

![Split by parts number](images/Splitter/SplitByPartsNumber.png)

## SplitObjectsByGrid

[SplitObjectsByGrid](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByGrid*) methods split each object by the specified grid. Objects will be split at points of crossing the grid.

Grid times must be nonnegative and in ascending order without duplication. If splitting encounters a repeated or decreasing grid time, it throws `InvalidOperationException`. This includes steps that become zero after conversion to MIDI ticks.

You can try out the method in the [`Melanchall.DryWetMidi.PianoRoll`](../../samples/Piano-roll.md#by-grid) sample app.

The image below illustrates splitting notes and chord by the same grid:

![Split by grid](images/Splitter/SplitByGrid.png)

## SplitObjectsAtDistance

[SplitObjectsAtDistance](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsAtDistance*) methods split each object at the specified distance or by the specified ratio from start or end of an object (which is defined by `from` parameter). It is necessary to specify the `lengthType` argument for splitting by ratio to meet your expectations.

You can try out the method in the [`Melanchall.DryWetMidi.PianoRoll`](../../samples/Piano-roll.md#at-a-distance) sample app.

The image below illustrates splitting notes and chord at the same distance from the start of an object:

![Split at distance by step from start](images/Splitter/SplitAtDistanceByStepFromStart.png)

Next image illustrates splitting notes and chord by the ratio of `0.25` from the end of an object:

![Split at distance by ratio from end](images/Splitter/SplitAtDistanceByRatioFromEnd.png)