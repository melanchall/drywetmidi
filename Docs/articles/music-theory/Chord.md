---
uid: a_mt_chord
---

# Chord

[Chord](xref:Melanchall.DryWetMidi.MusicTheory.Chord) represents a musical chord as a collection of note names. Some examples of usage:

```csharp
// Create chord by root note name and intervals from root
var chordByIntervals = new Chord(NoteName.A, Interval.FromHalfSteps(2), Interval.FromHalfSteps(5));

// Create A B chord
var chordByNotesNames = new Chord(NoteName.A, NoteName.B);

// Create C Major chord
var cMajorTriad = Chord.GetByTriad(NoteName.C, ChordQuality.Major);

// ... or parse it from string
var cMajorTriadFromString = Chord.Parse("C");

// Parse more complex chord from string
var cAug7Chord = Chord.Parse("Caug7");
```

Last chord will contain C, E, G# and A# notes as expected.

Chords parsing uses the [Chord Names Table (CNT)](#chords-names-table) so not all possible chords can be parsed since CNT contains a limited set of chords naming rules. If you notice that some known chord name is not parsed by DryWetMIDI, please [create an issue on GitHub](https://github.com/melanchall/drywetmidi/issues/new) and CNT will be extended. See the following section for details.

You can see chord names recognition in action in the [`Melanchall.DryWetMidi.PianoRoll`](xref:a_samples_piano_roll#bottom-panel) sample app which shows the name of the chord formed by currently sounding notes.

## Parsing

The following strings can be parsed to `Chord`:

`RootNote ChordCharacteristic`  
`RootNote ChordCharacteristic/BassNote`

where

* **RootNote** is the root note of a chord, for example, `A` or `C#`.
* **ChordCharacteristic** is a combination of chord quality, altered and added tones and so on. See [Chords names table](#chords-names-table) section below to learn what characteristics are supported by the library.
* **BassNote** is an added bass note the chord will be placed over.

Examples of valid chord strings:

`C`  
`Caug7`  
`Cm`  
`Am`  
`Cm7`  
`CmM7`  
`Csus2`  
`C9sus4`  
`F/G`  
`C7b5`

## Chords names table

The following table shows which chords are currently supported for parsing from strings and for retrieving names from chord notes. The first column lists chord names, and the second one shows the intervals from the root. For example, intervals `0 1 5` for `C` give us the following chord: `C C# F`.

|Names|Intervals|
|-----|---------|
|`maj`<br/>`M`<br/>` `|`0 4 7`|
|`min`<br/>`m`|`0 3 7`|
|`sus4`|`0 5 7`|
|`sus2`|`0 2 7`|
|`b5`|`0 4 6`|
|`dim`|`0 3 6`|
|`aug`|`0 4 8`|
|`min6`<br/>`m6`|`0 3 7 9`|
|`maj6`<br/>`M6`<br/>`6`|`0 4 7 9`|
|`7`|`0 4 7 10`|
|`7sus4`|`0 5 7 10`|
|`7sus2`|`0 2 7 10`|
|`min7`<br/>`m7`|`0 3 7 10`|
|`min9`<br/>`min7(9)`<br/>`m9`<br/>`m7(9)`|`0 3 7 10 14`<br/>`0 3 10 14`|
|`min11`<br/>`min7(9,11)`<br/>`m11`<br/>`m7(9,11)`|`0 3 7 10 14 17`<br/>`0 3 10 14 17`|
|`maj7`|`0 4 7 11`|
|`maj7(9)`<br/>`M7(9)`|`0 4 7 11 14`<br/>`0 4 11 14`|
|`maj7(#11)`<br/>`M7(#11)`|`0 4 7 11 14 18`<br/>`0 4 11 14 18`|
|`maj7(13)`<br/>`M7(13)`|`0 4 7 11 21`<br/>`0 4 11 21`|
|`maj7(9,13)`<br/>`M7(9,13)`|`0 4 7 11 14 21`<br/>`0 4 11 14 21`|
|`maj7#5`<br/>`M7#5`|`0 4 8 11`|
|`maj7#5(9)`<br/>`M7#5(9)`|`0 4 8 11 14`|
|`minMaj7`<br/>`mM7`|`0 3 7 11`|
|`minMaj7(9)`<br/>`mM7(9)`|`0 3 7 11 14`<br/>`0 3 11 14`|
|`5`|`0 7`|
|`7b5`<br/>`dom7dim5`<br/>`7dim5`|`0 4 6 10`|
|`ø`<br/>`ø7`<br/>`m7b5`<br/>`min7dim5`<br/>`m7dim5`<br/>`min7b5`|`0 3 6 10`|
|`aug7`<br/>`7#5`<br/>`7+5`|`0 4 8 10`|
|`7#9`<br/>`7+9`|`0 4 7 10 15`|
|`dim7`|`0 3 6 9`|
|`add9`|`0 4 7 14`|
|`minAdd9`<br/>`mAdd9`|`0 3 7 14`|
|`maj6(9)`<br/>`6(9)`<br/>`6/9`<br/>`M6/9`<br/>`M6(9)`|`0 4 7 9 14`<br/>`0 4 9 14`|
|`min6(9)`<br/>`m6(9)`<br/>`m6/9`<br/>`min6/9`|`0 3 7 9 14`<br/>`0 3 9 14`|
|`9`|`0 4 7 10 14`|
|`9sus4`|`0 5 7 10 14`|
|`11`|`0 4 7 10 14 17`|
|`7b9`|`0 4 7 10 13`|
|`add11`|`0 4 7 17`|
|`7#11`<br/>`7+11`<br/>`7(#11)`<br/>`7aug11`|`0 4 7 10 18`|
|`maj7b5`<br/>`M7b5`|`0 4 6 11`|
|`dimMaj7`<br/>`dim(maj7)`|`0 3 6 11`|
|`m7#5`<br/>`mAug7`<br/>`min7#5`|`0 3 8 10`|
|`7b13`<br/>`7(b13)`|`0 4 7 10 20`|
|`11no9`<br/>`7add11`|`0 4 7 10 17`|
|`maj7add11`<br/>`maj7(11)`<br/>`M7add11`<br/>`M7(11)`|`0 4 7 11 17`|
|`minAdd11`<br/>`mAdd11`|`0 3 7 17`|
|`min13no9`<br/>`m13no9`|`0 3 7 10 21`|
|`ø9`<br/>`m9b5`<br/>`min9b5`|`0 3 6 10 14`|
|`9#5`<br/>`aug9`<br/>`9+5`|`0 4 8 10 14`|
|`13`<br/>`dom13`|`0 4 7 10 14 21`<br/>`0 4 7 10 14 17 21`|
|`maj9(11)`<br/>`maj7(9,11)`<br/>`M7(9,11)`|`0 4 7 11 14 17`|
|`min13`<br/>`m13`|`0 3 7 10 14 21`<br/>`0 3 7 10 14 17 21`|
|`9b13`<br/>`9(b13)`|`0 4 7 10 14 20`|
|`minMaj9(11)`<br/>`mM7(9,11)`|`0 3 7 11 14 17`|
|`maj13`<br/>`M13`|`0 4 7 11 14 17 21`|