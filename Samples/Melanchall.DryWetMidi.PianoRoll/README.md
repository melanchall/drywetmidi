# Melanchall.DryWetMidi.PianoRoll

A cross-platform desktop piano roll editor built with [Avalonia](https://avaloniaui.net) on top of [DryWetMIDI](https://github.com/melanchall/drywetmidi). The app shows DryWetMIDI features in action:

* drawing, selecting, moving, resizing and deleting notes, changing their velocity, undo and redo;
* playback via a MIDI output endpoint with tempo, speed and looped playback region;
* recording notes from a MIDI input endpoint;
* automatic tracking of connected and disconnected MIDI devices;
* different time formats (metric, musical, bars/beats/ticks, bars/beats/fraction) and grid steps;
* generating notes by a scale;
* splitting, merging and quantizing notes with DryWetMIDI tools;
* recognizing chords formed by currently sounding notes.

Please read the [Piano roll](https://melanchall.github.io/drywetmidi/articles/samples/Piano-roll.html) article of the DryWetMIDI documentation for the detailed description of the app.

## Getting the app

Compiled self-contained builds for Windows, macOS and Linux (x64 and Arm64) are available as artifacts of the [Build PianoRoll Sample](https://github.com/melanchall/drywetmidi/actions/workflows/build-sample-pianoroll.yml) workflow runs. See the [Getting the app](https://melanchall.github.io/drywetmidi/articles/samples/Piano-roll.html#getting-the-app) section of the article for details.

To build the app from source, run the following command in this folder, replacing `<rid>` with the runtime identifier of your platform (for example, `win-x64` or `osx-arm64`):

```text
dotnet publish Melanchall.DryWetMidi.PianoRoll/Melanchall.DryWetMidi.PianoRoll.csproj -c Release -r <rid>
```

Please note that DryWetMIDI supports MIDI endpoints only on Windows and macOS, so MIDI input and output are not available on Linux.
