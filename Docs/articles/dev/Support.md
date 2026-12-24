---
uid: a_support
---

# Support

Here you'll find information about how to create good issues and discussions on the DryWetMIDI so I (author of the library) can help you with your problem as quickly as possible. The main rule – provide as many details as possible. I'm developing the library in my spare time and don't ask for money for it. Please respect my time.

> [!WARNING]
> If you make no effort to get your issue clear, I will make no effort to help you.

## Where to ask

* **Bug** – the library doesn't work as documented or crashes: create an issue using the [Bug report](https://github.com/melanchall/drywetmidi/issues/new?template=bug_report.yml) template.
* **Feature request** – you need an API the library doesn't provide: create an issue using the [Feature request](https://github.com/melanchall/drywetmidi/issues/new?template=feature_request.yml) template.
* **Question** – "How do I…?", "Is it possible to…?", "Why does my code…?": start a discussion in the [Q&A](https://github.com/melanchall/drywetmidi/discussions/categories/q-a) category. Please don't use issues for questions.

## Before you ask

Your problem may already be solved. Please check:

* common problems with [playback](xref:a_playback_commonproblems) and [devices](xref:a_devices_commonproblems);
* the [Using in Unity](xref:a_develop_unity) article if you use the library in Unity;
* the [Supported OS](xref:a_develop_supported_os) article to see what API is available on your platform;
* the [Migration to 9](xref:a_develop_migration_to_9) article and the [Obsolete API](../../obsolete/obsolete.md) page if your code stopped compiling or working after updating the library;
* [closed issues](https://github.com/melanchall/drywetmidi/issues?q=is%3Aissue%20state%3Aclosed) and [discussions](https://github.com/melanchall/drywetmidi/discussions) – maybe someone already had the same problem.

## What to provide

Things to pay attention to are (from the most important ones):

1. What version of the library do you use? Please specify the exact version (for example, `9.0.0`), "latest" is not a version. Also specify the package: full one, [nativeless](xref:a_develop_nativeless) one or Unity asset.
2. What is your operating system, CPU architecture and .NET runtime / target framework of your project?
3. What version of Unity do you use, if you use the library in Unity?
4. Provide a minimal code sample (as text, not as a screenshot!) and point me to the place where the error occurred or where you need to do something. Please read the [Minimal reproducible example](#minimal-reproducible-example) section below.
5. If possible, provide MIDI files you have a problem with or create sample ones to reproduce the error or show what you want to do. You can attach files to an issue or a discussion by dragging and dropping them into the text field (put them into a ZIP archive if GitHub refuses to attach them as is).
6. Provide the full exception text with its stack trace (the result of the `ToString` method of the exception), as text, in case of exception or build error.
7. For problems related to platform-specific API (devices, playback, tick generators, native libraries loading), please provide the output of the `drywetmidi check-api` command. Please read the [check-api](xref:a_develop_utility_checkdwmapi) article to learn more about the command and the [Installation](Cli.md#installation) section of the [DryWetMIDI CLI](xref:a_develop_cli) article to see how to get the tool.
8. Describe your goal, not only your attempt. Tell what you want to achieve in the end and not only the specific call you're stuck on. Very often there is a simpler way to get the result you need.
9. Use proper MIDI terminology. Official MIDI specification can be found on the [midi.org](https://midi.org/midi-1-0-detailed-specification).
10. Make sure you're comfortable with the basics of .NET (C#/VB.NET). I'm glad to help with DryWetMIDI, but I can't teach the language itself. If you're just starting, Microsoft's [C# tutorials](https://learn.microsoft.com/dotnet/csharp/tour-of-csharp/tutorials/) are a great place to begin.
11. Use formatting for your messages (especially for code blocks):  
    * on GitHub use [Markdown](https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax);
    * on emails use formatting provided by your mail client.
12. Use the English language.
13. Provide a short and precise title and put all required info in the description.
14. Reply to follow-up questions. If I ask you for more information, the issue gets the `needs_info` label. Such issues are closed if there is no reply within 30 days.

## Minimal reproducible example

A minimal reproducible example is the smallest program which demonstrates the problem. Please follow these rules:

* Use a console application. Don't send a whole Unity project or your application – reproduce the problem in a few lines of code without UI and unrelated logic. If the problem appears only in Unity, provide the smallest script (`MonoBehaviour`) reproducing it.
* Remove everything not related to the problem. If you can remove a line and the problem still occurs, remove it.
* Include all the data needed to run the code: MIDI files, names of devices, settings.
* Describe the expected and the actual behavior.

Here is an example of a good code sample:

```csharp
using System;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;

var midiFile = MidiFile.Read("Example.mid");
var notes = midiFile.GetNotes();

Console.WriteLine(notes.Count);

// Expected: 120 (the file contains 120 notes, DAW shows them all)
// Actual: 119
```

## Good vs. bad

Here are some examples of bad and good titles:

| Bad | Good |
| --- | ---- |
| Doesn't work | `Playback` skips notes with the same start time on Windows |
| Help!!! | `MidiFile.Read` throws `InvalidMetaEventParameterValueException` on a file exported from FL Studio |
| Problem with devices | `InputEndpoint` doesn't raise `EventReceived` after reconnecting a USB device on macOS |

And examples of bad and good descriptions:

| Bad | Good |
| --- | ---- |
| My code doesn't work, please help. | DryWetMIDI 9.0.0, Windows 11 x64, .NET 8. I want to remove all drum notes from a file. Here is my code: … Attached MIDI file contains 10 drum notes on channel 10, but after the code is executed 2 notes remain. |
| Screenshot of code with an error highlighted. | The code as text in a code block and the full exception text with its stack trace. |

## Examples of good issues

Bug reports:

* [Unity: Editor crash when (dis-)connecting input devices](https://github.com/melanchall/drywetmidi/issues/318)
* [`ManageTempoMap` fails on empty `MidiFile`](https://github.com/melanchall/drywetmidi/issues/321) – code and full stack trace provided.
* [`MergeObjects` does not have the same behavior as `MergeNotes`](https://github.com/melanchall/drywetmidi/issues/225) – code and screenshots of the expected and actual results provided.

Feature requests:

* [Feature request: BytesToMidiEventConverter method to convert bytes that contain multiple MIDI events into list of MIDI events](https://github.com/melanchall/drywetmidi/issues/134) – a clear use case is described.

Questions:

* [Playback Loop=True skips empty steps in the end of a Pattern](https://github.com/melanchall/drywetmidi/issues/298)
* [MIDI Tempo changes count returns 1 but the song has 6 tempo changes.](https://github.com/melanchall/drywetmidi/issues/281) – short, with code and a link to the MIDI file, answered with one comment.
* [Get total number of Beats in a midi file?](https://github.com/melanchall/drywetmidi/issues/357) – the goal and what was already tried are stated.
