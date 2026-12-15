---
uid: a_develop_utility_checkdwmapi
---

# check-api

`check-api` command of the [DryWetMIDI CLI](Cli.md) tool is used to check basic functions of DryWetMIDI library taking special care about platform-specific features (devices, tick generators, playback and so on). You may be kindly asked to run it to help investigate issues with the library.

> [!NOTE]
> This command was previously shipped as a separate utility named **CheckDwmApi**.

If you have questions regarding the command, please feel free to create an [issue](https://github.com/melanchall/drywetmidi/issues/new) or [discussion](https://github.com/melanchall/drywetmidi/discussions/new/choose) on GitHub, or send an email.

## Getting the tool

First of all, you need to get the tool. The simplest way is to install it as a .NET tool:

```text
dotnet tool install --global Melanchall.DryWetMidi.Cli
```

or just run it without installation via `dnx`:

```text
dnx Melanchall.DryWetMidi.Cli check-api
```

If you don't have .NET SDK installed, you can download a standalone bundle for your operating system and CPU architecture. Please read the [Installation](Cli.md#installation) section of the DryWetMIDI CLI article to learn more.

## Running the command

> [!WARNING]
> If you're on Windows and the virtual-device API is unavailable, you need to have a virtual MIDI device installed to run the command. The tool will ask you for the name of a virtual MIDI device to use during the testing process, so you can specify any name and use any application to create a MIDI device (loopMIDI, loopBe1 and so on).

Open your command line shell in any folder you want and run:

```text
drywetmidi check-api
```

(or `./drywetmidi check-api` if you're using a standalone bundle on macOS or Linux, and `.\drywetmidi check-api` on Windows).

The tool will guide you through the testing process. You just need to follow the instructions shown in the console window.

At the end of the testing process, the tool will generate a report file named **DryWetMidiCheckApiReport.txt** in the current folder (the folder where you've run the command). The file will be opened automatically after the testing process is finished (or you can open it manually). You can send the content of this file to the DryWetMIDI developer to help investigate issues with the library.

The command has the following options:

* `--non-interactive` – run without any user interaction: don't ask for input, don't open the report file and don't wait for a key press at the end;
* `--fail-on-task-failure` – exit with a non-zero code if any of the checks failed.

Run `drywetmidi check-api --help` to see the command syntax and description of options.

Report will contain exactly what you will see in the console window during the testing process with elapsed time prefixes on each line. For example:

```text
[00:00.008] ================================================================================
[00:00.008] [1] Write system information
[00:00.010] --------------------------------------------------------------------------------
[00:00.010] Writes system information to the report.
[00:00.010] ================================================================================
[00:00.011] Retrieving system information...
[00:00.011] - info providers obtained for the current OS
[00:00.013] Retrieving CpuArchitecture...
[00:00.018] Executing command: cmd /C echo %PROCESSOR_ARCHITECTURE%
[00:00.036] - waiting process exited for 00:00:10...
[00:00.051] - executed
[00:00.052] - output received
[00:00.052] - CPU arch: AMD64
```