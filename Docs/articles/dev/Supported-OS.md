---
uid: a_develop_supported_os
---

# Supported OS

This article describes what operating systems the library supports and what parts of its API can be used on those systems.

First of all, please take a look at the start of the [Project health](xref:a_develop_project_health) article which states DryWetMIDI consists of two parts logically – **Core API** and **Multimedia API**. Now we can define what APIs and where you can use across different platforms:

## Core API

Can be used on any platform .NET supports. You can find the list of the supported platforms here – [https://github.com/dotnet/core/tree/main/release-notes](https://github.com/dotnet/core/tree/main/release-notes). Just open the folder that corresponds to the version of .NET you're interested in and open **supported-os.md** file there. For example, for .NET 7 the file is [https://github.com/dotnet/core/blob/main/release-notes/7.0/supported-os.md](https://github.com/dotnet/core/blob/main/release-notes/7.0/supported-os.md).

## Multimedia API

Can be used currently on Windows, macOS and Linux. Here is the list of the key classes:

* [InputEndpoint](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint);
* [OutputEndpoint](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint);
* [VirtualDevice](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice);
* [EndpointsWatcher](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher);
* [HighPrecisionTickGenerator](xref:Melanchall.DryWetMidi.Multimedia.HighPrecisionTickGenerator).

The API is backed by native libraries shipped with the NuGet package for the following platforms:

| OS | Architectures | Minimum version | Native MIDI API |
| -- | ------------- | --------------- | --------------- |
| Windows | x64 | Windows 8.1 / Windows Server 2012 R2 | WinMM, [Windows MIDI Services](https://microsoft.github.io/MIDI/) |
| Windows | ARM64 | Windows 11 | WinMM, [Windows MIDI Services](https://microsoft.github.io/MIDI/) |
| macOS | x64 (Intel) | macOS 10.15 | Core MIDI |
| macOS | ARM64 (Apple Silicon) | macOS 11 | Core MIDI |
| Linux | x64 | glibc 2.35 (for example, Ubuntu 22.04) | ALSA sequencer |
| Linux | ARM64 | glibc 2.35 (for example, Ubuntu 22.04) | ALSA sequencer |

Please note that the versions above are requirements of the native libraries only. The .NET runtime your application runs on can require a newer version of the OS (see the [Core API](#core-api) section).

You can check at runtime which native API is used and what features are available on the current system with the [`LibraryConfiguration`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration) class:

* [`GetApiType`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.GetApiType);
* [`IsEndpointsWatcherApiAvailable`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.IsEndpointsWatcherApiAvailable);
* [`IsVirtualDeviceApiAvailable`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.IsVirtualDeviceApiAvailable);
* [`IsEndpointsMultiClientAccessAvailable`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.IsEndpointsMultiClientAccessAvailable).

### Windows

The native library requires the [Microsoft Visual C++ Redistributable](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist) for Visual Studio 2015–2022 (or later) for the architecture of your process to be installed.

DryWetMIDI uses one of two native MIDI APIs on Windows:

* **Windows MIDI Services** – used if all the following conditions are met:
  * Windows 11 version 25H2 (build 26200) or later is installed (see Microsoft's [minimum system requirements](https://microsoft.github.io/MIDI/kb/minimum-requirements/));
  * Windows MIDI Services is installed, its service is available and the system is not in the legacy or hybrid legacy API mode (see [How to change API mode](https://microsoft.github.io/MIDI/kb/how-to-change-api-mode/));
  * [`UseWindowsMidiServices`](xref:Melanchall.DryWetMidi.Configuration.WindowsConfiguration.UseWindowsMidiServices) is set to `true` (the default value).
* **WinMM** – used in all other cases.

You can find out why Windows MIDI Services is not used via the [`WindowsMidiServicesStatus`](xref:Melanchall.DryWetMidi.Configuration.WindowsConfiguration.WindowsMidiServicesStatus) property.

If you encounter problems with the newer Windows MIDI Services API, you can have DryWetMIDI use the established WinMM API instead. Set the property before the first use of any library API that requires the native MIDI API:

```csharp
LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = false;
```

This switches DryWetMIDI's API, not the system-wide MIDI mode. The virtual device and endpoints watcher APIs will be unavailable, but multi-client access can still work through WinMM when Windows MIDI Services handles the legacy API (see the table below).

If you're using Windows MIDI Services, please don't skip installing monthly Windows updates. For example, the September, October, and November 2026 D-week (optional non-security preview) updates have been essential because they fixed a large number of issues.

The optional **Tools** package from the [Microsoft MIDI releases](https://github.com/microsoft/MIDI/releases) contains utilities such as `midi.exe`, which can help diagnose Windows MIDI Services and MIDI setup problems. Expand the release's **Assets** and choose the Tools installer for your Windows architecture (x64 or ARM64). Follow the release notes for installation and compatibility instructions.

The following table shows what API can be used depending on the Windows version:

| API | Windows 8.1, Windows 10, Windows 11 before 25H2 | Windows 11 25H2 and later (WinMM) | Windows 11 25H2 and later (Windows MIDI Services) |
| --- | :---: | :---: | :---: |
| [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) | <span style="color: green;">&#10004;</span> | <span style="color: green;">&#10004;</span> | <span style="color: green;">&#10004;</span> |
| [`OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint) | <span style="color: green;">&#10004;</span> | <span style="color: green;">&#10004;</span> | <span style="color: green;">&#10004;</span> |
| [`VirtualDevice`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice) | ❌ | ❌ | <span style="color: green;">&#10004;</span> <sup>1</sup> |
| [`EndpointsWatcher`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher) | ❌ | ❌ | <span style="color: green;">&#10004;</span> |
| [`HighPrecisionTickGenerator`](xref:Melanchall.DryWetMidi.Multimedia.HighPrecisionTickGenerator) | <span style="color: green;">&#10004;</span> | <span style="color: green;">&#10004;</span> | <span style="color: green;">&#10004;</span> |
| Access to an endpoint by multiple clients | Conditional <sup>2</sup> | Conditional <sup>2</sup> | <span style="color: green;">&#10004;</span> |

<sup>1</sup> The Basic MIDI 1.0 Loopback transport of Windows MIDI Services must be available. If it is missing, expand the **Assets** of a suitable release on the [Microsoft MIDI releases page](https://github.com/microsoft/MIDI/releases), download the **Transports** installer for your Windows architecture (x64 or ARM64), and follow the release notes to install it. The package may contain preview transports.

<sup>2</sup> Multi-client access is available when Windows MIDI Services handles WinMM requests, including on WMS-enabled Windows 11 24H2 systems. It is unavailable in the system-wide legacy and hybrid API modes, and when the MIDI service (`midisrv`) is disabled. [`IsEndpointsMultiClientAccessAvailable`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.IsEndpointsMultiClientAccessAvailable*) returns `true` if DryWetMIDI uses Windows MIDI Services; otherwise, it checks whether Windows MIDI Services handles WinMM requests, independently of the [`UseWindowsMidiServices`](xref:Melanchall.DryWetMidi.Configuration.WindowsConfiguration.UseWindowsMidiServices) setting.

Windows Server follows the same rules as the Windows client version with the same build number. For example, Windows Server 2025 (build 26100) is below build 26200, so only WinMM is used there.

### macOS

DryWetMIDI uses Core MIDI on macOS. All the Multimedia API is available on all supported versions:

| API | macOS 10.15 and later (x64), macOS 11 and later (ARM64) |
| --- | :---: |
| [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) | <span style="color: green;">&#10004;</span> |
| [`OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint) | <span style="color: green;">&#10004;</span> |
| [`VirtualDevice`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice) | <span style="color: green;">&#10004;</span> |
| [`EndpointsWatcher`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher) | <span style="color: green;">&#10004;</span> |
| [`HighPrecisionTickGenerator`](xref:Melanchall.DryWetMidi.Multimedia.HighPrecisionTickGenerator) | <span style="color: green;">&#10004;</span> |
| Access to an endpoint by multiple clients | <span style="color: green;">&#10004;</span> |

### Linux

DryWetMIDI uses the ALSA sequencer on Linux. The native library requires:

* the ALSA library (`libasound.so.2`, usually provided by the `libasound2` or `libasound2t64` package);
* the ALSA sequencer kernel module (`snd-seq`) to be loaded, so the `/dev/snd/seq` device exists;
* read and write access to `/dev/snd/seq` for the user running your application (usually it's enough for the user to be a member of the `audio` group).

You can check that the ALSA sequencer is available with the `aconnect -l` command from the `alsa-utils` package.

The [`Id`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint.Id) of an endpoint on Linux is the ALSA sequencer address in the `client:port` form. ALSA ports can be both readable and writable (for example, ports of a [`VirtualDevice`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice)), so the input and output endpoints of the same port have the same ID.

If the native library can't be loaded (for example, the ALSA library is not installed, or the system is based on musl or runs on 32-bit ARM), DryWetMIDI treats Linux as an unsupported system for the Multimedia API as it did before: the API throws [`FeatureNotAvailableException`](xref:Melanchall.DryWetMidi.Common.FeatureNotAvailableException), and [`Playback`](xref:Melanchall.DryWetMidi.Multimedia.Playback) uses [`RegularPrecisionTickGenerator`](xref:Melanchall.DryWetMidi.Multimedia.RegularPrecisionTickGenerator) by default.

The same happens if your application runs on .NET installed as a snap package (for example, with `snap install dotnet`). The snap .NET runtime uses the C library of its snap base (for example, glibc 2.35 of `core22`) instead of the system one, so it can't load the system ALSA library or native libraries built on a newer system. Install .NET with a package manager (for example, `apt`) or the `dotnet-install` script instead.

All the Multimedia API is available on Linux:

| API | Linux with the ALSA sequencer |
| --- | :---: |
| [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) | <span style="color: green;">&#10004;</span> |
| [`OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint) | <span style="color: green;">&#10004;</span> |
| [`VirtualDevice`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice) | <span style="color: green;">&#10004;</span> |
| [`EndpointsWatcher`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher) | <span style="color: green;">&#10004;</span> |
| [`HighPrecisionTickGenerator`](xref:Melanchall.DryWetMidi.Multimedia.HighPrecisionTickGenerator) | <span style="color: green;">&#10004;</span> |
| Access to an endpoint by multiple clients | <span style="color: green;">&#10004;</span> |

Each ALSA sequencer port is represented by a separate endpoint and the name of the endpoint is the name of the port. [`GetDeviceInformation`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint.GetDeviceInformation) returns information about the ALSA sequencer client owning the port (manufacturer, model and driver version are not provided by ALSA, so they are `null`). Please note that the ALSA sequencer can't transmit undefined system common and real-time messages (`0xF4`, `0xF5`, `0xF9` and `0xFD` status bytes), so an attempt to send such a message throws an exception.
