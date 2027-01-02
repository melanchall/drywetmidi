---
uid: a_develop_cli
---

# DryWetMIDI CLI

**DryWetMIDI CLI** is a command-line tool (the command is `drywetmidi`) built on top of the DryWetMIDI library. It's used to check MIDI-related things on your system. You may be kindly asked to run it to help investigate issues with the library.

The following commands are available:

* **[check-api](Cli-check-api.md)** – executes basic checks of DryWetMIDI library functions taking special care about platform-specific features (see [Multimedia API](xref:a_develop_supported_os#multimedia-api));
* **[send](#send)** – sends note and other events to an output MIDI endpoint;
* **[receive](#receive)** – listens for incoming MIDI data from an input MIDI endpoint and immediately prints the data;
* **[list-endpoints](#list-endpoints)** – shows the tree of input and output MIDI endpoints grouped by devices and updates it when endpoints are added or removed.

The tool is available for the following operating systems and CPU architectures:

* Windows: `x64`, `arm64`;
* macOS: `x64` (Intel), `arm64` (Apple Silicon);
* Linux: `x64`, `arm64`.

Please note that `send`, `receive` and `list-endpoints` commands use [devices API](xref:a_develop_supported_os#multimedia-api) which requires the ALSA sequencer on Linux (see the [Linux](xref:a_develop_supported_os#linux) section of the Supported OS article).

If you have questions regarding the tool, please feel free to create an [issue](https://github.com/melanchall/drywetmidi/issues/new) or [discussion](https://github.com/melanchall/drywetmidi/discussions/new/choose) on GitHub, or send an email. Of course, you can see [the source code](https://github.com/melanchall/drywetmidi/tree/develop/Utilities/Cli) of the tool.

## Installation

There are two ways to get the tool:

* install it as a [.NET tool](#install-as-net-tool) (requires .NET SDK);
* download a [standalone bundle](#download-standalone-bundle) (no .NET installation required).

### Install as .NET tool

The tool is published on NuGet as the [Melanchall.DryWetMidi.Cli](https://www.nuget.org/packages/Melanchall.DryWetMidi.Cli) package. You need to have [.NET SDK](https://dotnet.microsoft.com/download) 10 or later installed. The tool is self-contained and the right version for your operating system and CPU architecture is selected automatically, so you don't need to care about it.

To install the tool globally, run:

```text
dotnet tool install --global Melanchall.DryWetMidi.Cli
```

After that the `drywetmidi` command is available in your command line shell:

```text
drywetmidi --help
```

To install the latest prerelease version of the tool, add the `--prerelease` option:

```text
dotnet tool install --global Melanchall.DryWetMidi.Cli --prerelease
```

To update the tool to the latest version, run:

```text
dotnet tool update --global Melanchall.DryWetMidi.Cli
```

To uninstall the tool, run:

```text
dotnet tool uninstall --global Melanchall.DryWetMidi.Cli
```

Also you can run the tool without installing it via `dnx` (available starting with .NET SDK 10):

```text
dnx Melanchall.DryWetMidi.Cli check-api
```

### Download standalone bundle

If you don't have .NET SDK installed, you can download a standalone bundle of the tool – a ZIP archive containing the `drywetmidi` executable along with native libraries it requires. Bundles are named as `DryWetMIDI.CLI.<Version>-<OS>-<CPU-Arch>.zip` where `<OS>` is your operating system (`win`, `osx` or `linux`) and `<CPU-Arch>` is the CPU architecture (`x64` or `arm64`).

You can find bundles in the _Assets_ section of a [release on GitHub](https://github.com/melanchall/drywetmidi/releases). The latest development version of bundles can be found in the _Artifacts_ section (the _Binaries_ artifact) of the latest successful run of the [Build CLI](https://github.com/melanchall/drywetmidi/actions/workflows/build-cli.yml?query=branch%3Adevelop+is%3Asuccess) workflow on GitHub Actions. Please note that you need to be signed in to GitHub to download artifacts. Also artifacts are kept only for a limited period of time, so please always take the latest run.

If you're unsure what your CPU architecture is, you can execute a command in your command line shell:

* **Windows**:  
  in cmd:
  ```text
  echo %PROCESSOR_ARCHITECTURE%
  ```
  in PowerShell:
  ```text
  $env:PROCESSOR_ARCHITECTURE
  ```
* **macOS / Linux**:
  ```text
  uname -m
  ```

If you see, for example, `AMD64` or `x86_64`, your CPU architecture is `x64`. If you see `ARM64` or `aarch64`, your CPU architecture is `arm64`. In general, Intel and AMD processors use `x64` architecture, while Apple Silicon (M1, M2 and so on) processors use `arm64` architecture.

Extract the downloaded archive to any folder, open your command line shell in that folder and run the tool:

* **Windows**:
  ```text
  .\drywetmidi --help
  ```
* **macOS / Linux**:
  ```text
  ./drywetmidi --help
  ```

> [!NOTE]
> The tool is not signed, so on macOS you may see a message that the developer cannot be verified if the archive has been downloaded via a web browser. To allow the tool to run, remove the quarantine attribute from the extracted files by running `xattr -dr com.apple.quarantine .` in the folder.

## Usage

Each command starts by printing the summary of the library configuration (see [`LibraryConfiguration.GetConfigurationSummary`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.GetConfigurationSummary)): the version of DryWetMIDI, the native API used and the available capabilities.

The tool has built-in help. To see the list of available commands, run:

```text
drywetmidi --help
```

To see the description and syntax of a specific command, run:

```text
drywetmidi <command> --help
```

for example:

```text
drywetmidi check-api --help
```

To see the version of the tool, run:

```text
drywetmidi --version
```

## Commands

### check-api

```text
drywetmidi check-api [--non-interactive] [--fail-on-task-failure]
```

Executes basic checks of DryWetMIDI library functions and produces the report. Please read the [check-api](Cli-check-api.md) article to learn more.

### send

```text
drywetmidi send [--endpoint <name>]
```

Sends note and other events to an output MIDI endpoint. If the `--endpoint` (`-e`) option is not specified, the tool shows the list of all output MIDI endpoints in the system and asks you to select one.

Then the tool asks you for data to send. You can specify the data in one of the following formats:

* a note with optional length: `C4`, `C4 1/8`, `C4 0:0:2` and so on;
* a sequence of hex bytes of MIDI events: `90 3C 64` and so on.

### receive

```text
drywetmidi receive [--endpoint <name> | --all]
```

Listens for incoming MIDI data from an input MIDI endpoint and immediately prints the data. If neither `--endpoint` (`-e`) nor `--all` (`-a`) option is specified, the tool shows the list of all input MIDI endpoints in the system and asks you to select one (or all of them). Press `Esc` to stop listening.

### list-endpoints

```text
drywetmidi list-endpoints
```

Shows the tree of input (`[IN]`) and output (`[OUT]`) MIDI endpoints grouped by devices they belong to. Endpoints without information about a device are shown under the `Unknown device` node. If the [endpoints watcher API](xref:a_dev_watcher) is available, the tree is updated when endpoints are added to or removed from the system, and the last changes are shown below the tree. Press `Esc` to exit (or `Ctrl+C` if the standard input is redirected).

Example of the output:

```text
├─ Arturia KeyStep 37
│  ├─ [IN]  KeyStep 37
│  └─ [OUT] KeyStep 37
├─ Roland UM-ONE
│  ├─ [IN]  UM-ONE
│  └─ [OUT] UM-ONE
└─ Unknown device
   └─ [OUT] Microsoft GS Wavetable Synth

Last change: 18:21:05 + [IN]  KeyStep 37 (Arturia KeyStep 37)
```
