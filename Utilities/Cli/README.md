# DryWetMIDI CLI

Command-line tool built on top of the [DryWetMIDI](https://github.com/melanchall/drywetmidi) library. It's used to check MIDI-related things on your system and to help investigate issues with the library.

## Installation

.NET SDK 10 or later is required.

```
dotnet tool install --global Melanchall.DryWetMidi.Cli
```

Add `--prerelease` to install the latest prerelease version. You can also run the tool without installation:

```
dnx Melanchall.DryWetMidi.Cli --help
```

The package contains self-contained builds for Windows (x64, arm64), macOS (x64, arm64) and Linux (x64, arm64); the right one is selected automatically.

Standalone bundles (no .NET required) are available in the Assets section of [GitHub releases](https://github.com/melanchall/drywetmidi/releases).

## Usage

```
drywetmidi <command> [options]
```

| Command | Description |
| --- | --- |
| `check-api` | Executes basic checks of DryWetMIDI functions and writes the report to the `DryWetMidiCheckApiReport.txt` file. |
| `send` | Sends note and other events to an output MIDI endpoint. |
| `receive` | Listens for incoming MIDI data from input MIDI endpoints. |
| `list-endpoints` | Shows the tree of input and output MIDI endpoints grouped by devices and updates it when endpoints are added or removed. |

Run `drywetmidi --help` or `drywetmidi <command> --help` to see the syntax and description of a command.

## Documentation

See the [DryWetMIDI CLI](https://melanchall.github.io/drywetmidi/articles/dev/Cli.html) article.
