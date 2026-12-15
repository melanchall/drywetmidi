---
uid: a_samples_piano_roll
---

# Piano roll

`Melanchall.DryWetMidi.PianoRoll` is a cross-platform desktop sample application built with [Avalonia](https://avaloniaui.net) on top of DryWetMIDI. It is a simple piano roll editor where you can draw notes, play them back via a MIDI output, record notes from a MIDI input and process them with DryWetMIDI tools like [splitter](xref:a_obj_splitting), [merger](xref:a_obj_merging) and [quantizer](xref:a_quantizer). The main purpose of the app is to show DryWetMIDI features in action, so you can try them out without writing a single line of code.

Source code of the app is located in the [Samples/Melanchall.DryWetMidi.PianoRoll](https://github.com/melanchall/drywetmidi/tree/develop/Samples/Melanchall.DryWetMidi.PianoRoll) folder of the DryWetMIDI repository.

## Getting the app

Compiled versions of the app are built by the [Build PianoRoll Sample](https://github.com/melanchall/drywetmidi/actions/workflows/build-sample-pianoroll.yml) GitHub Actions workflow. To download the app:

1. Open the [workflow runs list](https://github.com/melanchall/drywetmidi/actions/workflows/build-sample-pianoroll.yml) and select the latest successful run for the `develop` (or `master`) branch.
2. Scroll down to the **Artifacts** section of the run's summary page and download the artifact for your operating system and CPU architecture (you need to be signed in to GitHub to download artifacts).
3. Extract the `DryWetMIDI.PianoRoll-<rid>.zip` archive from the downloaded artifact and then extract the app from that archive.
4. Run the executable file from the extracted folder.

The following table shows which artifact you need:

| OS | CPU architecture | Artifact | Executable |
| -- | ---------------- | -------- | ---------- |
| Windows | x64 | `PianoRoll_win-x64` | `Melanchall.DryWetMidi.PianoRoll.exe` |
| Windows | Arm64 | `PianoRoll_win-arm64` | `Melanchall.DryWetMidi.PianoRoll.exe` |
| macOS | Intel (x64) | `PianoRoll_osx-x64` | `Melanchall.DryWetMidi.PianoRoll` |
| macOS | Apple silicon (Arm64) | `PianoRoll_osx-arm64` | `Melanchall.DryWetMidi.PianoRoll` |
| Linux | x64 | `PianoRoll_linux-x64` | `Melanchall.DryWetMidi.PianoRoll` |
| Linux | Arm64 | `PianoRoll_linux-arm64` | `Melanchall.DryWetMidi.PianoRoll` |

Each build is a self-contained single-file application, so you don't need to install .NET to run it. Please note the following:

* The app is not signed, so your OS can warn you when you run it for the first time. On Windows, SmartScreen can show the **Windows protected your PC** dialog; click **More info** and then **Run anyway**. On macOS, Gatekeeper can block the app; right-click (or Control-click) the executable in Finder, select **Open** and confirm, or allow the app in **System Settings** → **Privacy & Security**.
* DryWetMIDI supports MIDI endpoints only on Windows and macOS (see [Supported OS](xref:a_develop_supported_os) article). On Linux you can use the app as a piano roll editor and play notes back without sound, but MIDI input and output are not available.

### Building from source

You can also build the app yourself with the [.NET SDK](https://dotnet.microsoft.com/download) version required by the project. Run the following command in the `Samples/Melanchall.DryWetMidi.PianoRoll` folder, replacing `<rid>` with the [runtime identifier](https://learn.microsoft.com/dotnet/core/rid-catalog) of your platform (for example, `win-x64` or `osx-arm64`):

```text
dotnet publish Melanchall.DryWetMidi.PianoRoll/Melanchall.DryWetMidi.PianoRoll.csproj -c Release -r <rid>
```

## Interface overview

The following image shows the main window of the app:

![Piano roll](images/PianoRoll/Overview.png)

Numbered elements are:

1. **Time display**. Shows the current position of the playhead and the bounds of the playback region in the time format selected in the combo box below. See [Time and grid](#time-and-grid).
2. **Grid step and meter**. See [Time and grid](#time-and-grid).
3. **Tempo and speed** of playback. See [Playback](#playback).
4. **Input and output MIDI endpoints**. See [MIDI endpoints](#midi-endpoints).
5. **Transport buttons**: start/stop playback, move the playhead to the start, enable recording and follow the playhead. See [Playback](#playback) and [Recording](#recording).
6. **Generate** and **Process** buttons. See [Generating notes](#generating-notes) and [Processing notes](#processing-notes).
7. **Undo** and **Redo** buttons. See [Undo and redo](#undo-and-redo).
8. **Snap to grid** toggle. See [Snapping](#snapping).
9. **Help** button that opens a window with short descriptions of mouse and keyboard interactions.
10. **Ruler** with bar numbers. Drag on it to set the playback region (highlighted with blue).
11. **Piano keyboard**. Press a key to play its note on the selected output endpoint.
12. **Piano roll** with notes. The selected note is orange.
13. **Playhead**.
14. **Zoom sliders**. You can also hold `Ctrl` (Windows/Linux) or `⌃ Control` (macOS) and scroll the mouse wheel over the piano roll to zoom horizontally or over the keyboard to zoom vertically.
15. **MIDI functions status**. See [MIDI functions status](#midi-functions-status).
16. **Last played MIDI event**.
17. **Selected note info**: note name, time and length of the selected note.
18. **Playing notes and chord**: notes currently sounding and the name of the chord they form, if any. See [Bottom panel](#bottom-panel).

Click the **Help** button to see all the interactions supported by the app:

![Help window](images/PianoRoll/HelpWindow.png)

On macOS the app shows macOS key names, for example `⌃ Control` instead of `Ctrl` and `⌥ Option` instead of `Alt`.

## Editing notes

### Drawing notes

Drag across empty space of the piano roll to draw a note in that row. Press `Esc` while dragging to cancel:

![Drawing a note](images/PianoRoll/NoteDrawing.png)

### Selecting notes

Click a note to select it. `Ctrl`+click (Windows/Linux) or `⌃ Control`+click (macOS) a note to add it to or remove it from the selection. `Ctrl`+drag (Windows/Linux) or `⌃ Control`+drag (macOS) across empty space to add the notes inside or touching the rectangle to the selection. Click empty space to clear the selection. Selected notes are orange:

![Rectangle selection](images/PianoRoll/RectangleSelection.png)

### Moving, resizing and deleting notes

Drag a selected note to move all selected notes together. Drag a note's left or right edge to resize it; if the note is selected, all selected notes are resized together. Press `Delete` (Windows/Linux) or `fn+Delete (⌦)` (macOS) to remove the selected notes. Press `Esc` to cancel a move or resize.

### Changing velocity

The color of an unselected note shows its velocity: the higher the velocity, the more saturated the color. Hold `Alt` (Windows/Linux) or `⌥ Option` (macOS) and drag a note up or down to change its [velocity](xref:Melanchall.DryWetMidi.Interaction.Note.Velocity); a slider shows the new value. Press `Esc` to cancel the change:

![Changing velocity](images/PianoRoll/VelocityEditing.png)

### Undo and redo

Press `Ctrl+Z` (Windows/Linux) or `⌘ Command+Z` (macOS) or click **Undo** to revert the last notes edit, and press `Ctrl+Y` (Windows/Linux) or `⌘ Command+⇧ Shift+Z` (macOS) or click **Redo** to reapply it. Drawing, deleting, moving, resizing and changing velocity of notes, generating and processing notes, and all notes recorded during a single recording are undone as one step each.

### Snapping

When **Snap to grid** (the magnet button) is enabled, notes, recorded notes and playback region boundaries snap to the selected grid step. Hold `Shift` (Windows/Linux) or `⇧ Shift` (macOS) while moving or resizing notes to bypass snapping.

## Time and grid

The combo box under the time display selects the format of times and lengths used by the app. Each format corresponds to a DryWetMIDI [time span](xref:a_time_length) type:

| Format | Time span |
| ------ | --------- |
| Metric | [`MetricTimeSpan`](xref:Melanchall.DryWetMidi.Interaction.MetricTimeSpan) |
| Musical | [`MusicalTimeSpan`](xref:Melanchall.DryWetMidi.Interaction.MusicalTimeSpan) |
| Bar/Beat/Ticks | [`BarBeatTicksTimeSpan`](xref:Melanchall.DryWetMidi.Interaction.BarBeatTicksTimeSpan) |
| Bar/Beat/Fraction | [`BarBeatFractionTimeSpan`](xref:Melanchall.DryWetMidi.Interaction.BarBeatFractionTimeSpan) |

The selected format defines the time display, the information about the selected note in the bottom panel and the steps available in the **Step** combo box. The grid step is used to draw grid lines, to snap notes, to generate notes and in the **By grid** splitting and quantizing (see [Processing notes](#processing-notes)). **Meter** sets the [time signature](xref:Melanchall.DryWetMidi.Interaction.TimeSignature) of the [tempo map](xref:a_tempo_map) and so the length of a bar. It's hidden for the metric format since metric times don't depend on bars.

Times and lengths are converted between formats with the [`TimeConverter`](xref:Melanchall.DryWetMidi.Interaction.TimeConverter) and [`LengthConverter`](xref:Melanchall.DryWetMidi.Interaction.LengthConverter) classes using the current [`TempoMap`](xref:Melanchall.DryWetMidi.Interaction.TempoMap).

## Playback

Press `Space` or click the play button to start or stop playback of the notes via the selected output endpoint. The app uses the [`Playback`](xref:Melanchall.DryWetMidi.Multimedia.Playback) class (see [Playback](xref:a_playback_overview) article) created over an [`ObservableTimedObjectsCollection`](xref:Melanchall.DryWetMidi.Interaction.ObservableTimedObjectsCollection), so you can edit notes while they are playing (see [Dynamic changes](xref:a_playback_dynamic) article):

* Click empty space in the piano roll or use the **Move to start** button to move the playhead. The app calls [`MoveToTime`](xref:Melanchall.DryWetMidi.Multimedia.Playback.MoveToTime*) for that.
* Drag on the ruler to set a playback region, or drag its edges to resize it. Click away from the edges to clear it. The region is played in a loop using the [`PlaybackStart`](xref:Melanchall.DryWetMidi.Multimedia.Playback.PlaybackStart), [`PlaybackEnd`](xref:Melanchall.DryWetMidi.Multimedia.Playback.PlaybackEnd) and [`Loop`](xref:Melanchall.DryWetMidi.Multimedia.Playback.Loop) properties.
* **Tempo** sets the tempo in beats per minute via the [`SetTempoEvent`](xref:Melanchall.DryWetMidi.Core.SetTempoEvent) of the tempo map (see [`Tempo.FromBeatsPerMinute`](xref:Melanchall.DryWetMidi.Interaction.Tempo.FromBeatsPerMinute*)).
* **Speed** changes the [`Speed`](xref:Melanchall.DryWetMidi.Multimedia.Playback.Speed) of the playback without changing the tempo.
* Toggle **Follow playhead** to keep the playhead visible by scrolling the piano roll during playback.

## Recording

Select an input endpoint, enable recording with the record button and start playback. Notes you play on your MIDI device are added to the piano roll at the playhead position while playback is running. The app listens to the [`EventReceived`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint.EventReceived) event of the [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) (see [Input endpoint](xref:a_dev_input) and [Recording](xref:a_recording_overview) articles). All notes recorded during a single recording can be undone as one step. If **Snap to grid** is enabled, recorded notes snap to the grid.

## MIDI endpoints

**Input** and **Output** combo boxes list available [input](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) and [output](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint) endpoints grouped by their devices. Endpoints and devices are obtained with the [`InputEndpoint.GetAll`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint.GetAll) and [`OutputEndpoint.GetAll`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint.GetAll) methods and the [`GetDeviceInformation`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint.GetDeviceInformation) method. The lists are updated automatically when you connect or disconnect a device thanks to the [`EndpointsWatcher`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher) (see [Endpoints watcher](xref:a_dev_watcher) article).

The output endpoint is used for playback and for the piano keyboard: pressing a key sends a [`NoteOnEvent`](xref:Melanchall.DryWetMidi.Core.NoteOnEvent) via the [`SendEvent`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint.SendEvent*) method (see [Output endpoint](xref:a_dev_output) article). On Windows you can select **Microsoft GS Wavetable Synth** to hear notes without any external device.

## Generating notes

Click **Generate** to fill the piano roll with notes of a scale:

![Generate dialog](images/PianoRoll/GenerateDialog.png)

Select one of the predefined scales (fields of the [`ScaleIntervals`](xref:Melanchall.DryWetMidi.MusicTheory.ScaleIntervals) class) and the root note. The app builds a [`Scale`](xref:Melanchall.DryWetMidi.MusicTheory.Scale) (see [Scale](xref:a_mt_scale) article) and gets its notes with the [`GetNotes`](xref:Melanchall.DryWetMidi.MusicTheory.ScaleUtilities.GetNotes*) method. Generated notes replace all existing notes; each note has the length of the current grid step. The generation can be undone.

## Processing notes

Click **Process** to transform notes with one of the DryWetMIDI tools. The operation applies to the selected notes, or to all notes when nothing is selected. Each option of the dialog has the **?** button that opens the related DryWetMIDI documentation:

![Process dialog](images/PianoRoll/ProcessDialogSplit.png)

Time span fields (like distance, step or tolerance) accept any time span string supported by DryWetMIDI (see [Time and length](xref:a_time_length) article), for example, `0:0:1` (metric), `1/8` (musical), `1.0.0` (bars, beats and ticks) or `30` (MIDI ticks). Processing can be undone.

### Splitting notes

**Split notes** uses methods of the [`Splitter`](xref:Melanchall.DryWetMidi.Tools.Splitter) class (see [Objects splitting](xref:a_obj_splitting) article). There are four modes.

#### At a distance

Splits each note once at a distance from its start or end with the [`SplitObjectsAtDistance`](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsAtDistance*) method. Select where to measure the distance from (start or end of a note) and how to measure it: by **Ratio** of a note's length (with the length type to use) or by **Time span**.

#### By grid

Splits notes where they cross lines of the current piano roll grid, starting at time zero, with the [`SplitObjectsByGrid`](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByGrid*) method and [`SteppedGrid`](xref:Melanchall.DryWetMidi.Interaction.SteppedGrid):

![Splitting by grid](images/PianoRoll/SplitGrid.png)

#### By number of parts

Divides each note into the specified number of parts of equal length with the [`SplitObjectsByPartsNumber`](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByPartsNumber*) method. **Length type** defines the [type of time span](xref:Melanchall.DryWetMidi.Interaction.TimeSpanType) the parts' lengths are equal in.

#### By step

Splits each note repeatedly at intervals of the specified step measured from the note's start with the [`SplitObjectsByStep`](xref:Melanchall.DryWetMidi.Tools.Splitter.SplitObjectsByStep*) method.

### Merging notes

**Merge notes** merges nearby notes with the same note number and channel using the [`MergeObjects`](xref:Melanchall.DryWetMidi.Tools.Merger.MergeObjects*) method (see [Objects merging](xref:a_obj_merging) article):

![Merge options](images/PianoRoll/ProcessDialogMerge.png)

The options correspond to properties of [`ObjectsMergingSettings`](xref:Melanchall.DryWetMidi.Tools.ObjectsMergingSettings):

* **Tolerance** – [`Tolerance`](xref:Melanchall.DryWetMidi.Tools.ObjectsMergingSettings.Tolerance), the maximum gap between notes to consider them as nearby.
* **Velocity merging** – [`VelocityMergingPolicy`](xref:Melanchall.DryWetMidi.Tools.ObjectsMergingSettings.VelocityMergingPolicy).
* **Off velocity merging** – [`OffVelocityMergingPolicy`](xref:Melanchall.DryWetMidi.Tools.ObjectsMergingSettings.OffVelocityMergingPolicy).

Here is an example of merging with the tolerance of `30` ticks:

![Merging](images/PianoRoll/Merge.png)

### Quantizing notes

**Quantize notes** snaps notes to the current piano roll grid using the [`Quantizer`](xref:Melanchall.DryWetMidi.Tools.Quantizer) class (see [Quantizer](xref:a_quantizer) article):

![Quantize options](images/PianoRoll/ProcessDialogQuantize.png)

The options correspond to properties of [`QuantizingSettings`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings):

* **Target** – [`Target`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.Target): quantize start, end or both start and end of notes.
* **Quantizing level** – [`QuantizingLevel`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.QuantizingLevel): `1` moves notes to grid lines entirely, lower values move them only partially.
* **Distance calculation** – [`DistanceCalculationType`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.DistanceCalculationType).
* **Length type** – [`LengthType`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.LengthType).
* **Beyond zero** – [`QuantizingBeyondZeroPolicy`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.QuantizingBeyondZeroPolicy).
* **Beyond fixed end** – [`QuantizingBeyondFixedEndPolicy`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.QuantizingBeyondFixedEndPolicy).
* **Fix opposite end** – [`FixOppositeEnd`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.FixOppositeEnd).
* **Randomize** – [`RandomizingSettings`](xref:Melanchall.DryWetMidi.Tools.QuantizingSettings.RandomizingSettings) with [`ConstantBounds`](xref:Melanchall.DryWetMidi.Tools.ConstantBounds) defined by the left and right bounds.

Here is an example of quantizing note starts to the `1/8` grid:

![Quantizing](images/PianoRoll/Quantize.png)

## Bottom panel

The bottom panel shows the [MIDI functions status](#midi-functions-status), the last MIDI event sent to the output endpoint (reported by the [`EventPlayed`](xref:Melanchall.DryWetMidi.Multimedia.Playback.EventPlayed) event of the playback), information about the selected note, and the notes currently sounding. If the sounding notes form a chord, its name is shown too; the app gets it via the [`GetNames`](xref:Melanchall.DryWetMidi.MusicTheory.Chord.GetNames) method of the [`Chord`](xref:Melanchall.DryWetMidi.MusicTheory.Chord) class (see [Chord](xref:a_mt_chord) article).

### MIDI functions status

The left part of the bottom panel shows whether all MIDI functions are available on your system. If some of them are not, hover over the warning icon to see what is unavailable:

![MIDI functions status](images/PianoRoll/MidiStatusWarning.png)

For example, on Linux MIDI endpoints are not supported by DryWetMIDI, so the app can't play or record notes there. On Windows DryWetMIDI uses Windows MIDI Services when they are available and the legacy WinMM API otherwise (see [Supported OS](xref:a_develop_supported_os) article).
