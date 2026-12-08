---
uid: a_develop_supported_os
---

# Supported OS

This article describes what operating systems the library supports and what parts of its API can be used on those systems.

First of all, please take a look at the start of the [Project health](xref:a_develop_project_health) article which states DryWetMIDI consists of two parts logically – **Core API** and **Multimedia API**. Now we can define what APIs and where you can use across different platforms:

## Core API

Can be used on any platform .NET supports. You can find the list of the supported platforms here – [https://github.com/dotnet/core/tree/main/release-notes](https://github.com/dotnet/core/tree/main/release-notes). Just open the folder that corresponds to the version of .NET you're interested in and open **supported-os.md** file there. For example, for .NET 7 the file is [https://github.com/dotnet/core/blob/main/release-notes/7.0/supported-os.md](https://github.com/dotnet/core/blob/main/release-notes/7.0/supported-os.md).

## Multimedia API

Can be used currently on Windows and macOS only. Here is the list of the key classes:

* [InputEndpoint](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint);
* [OutputEndpoint](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint);
* [VirtualDevice](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice);
* [EndpointsWatcher](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher);
* [HighPrecisionTickGenerator](xref:Melanchall.DryWetMidi.Multimedia.HighPrecisionTickGenerator).

The API is backed by native libraries shipped with the NuGet package for the following platforms:

| OS | Architectures | Minimum version | Native MIDI API |
| -- | ------------- | --------------- | --------------- |
| Windows | x64, ARM64 | Windows 8.1 / Windows Server 2012 R2 | WinMM, [Windows MIDI Services](https://microsoft.github.io/MIDI/) |
| macOS | x64 (Intel) | macOS 10.15 | Core MIDI |
| macOS | ARM64 (Apple silicon) | macOS 11 | Core MIDI |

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
  * Windows 11 version 25H2 (build 26200) or later is installed;
  * Windows MIDI Services is installed, its service is available and the system is not in the legacy or hybrid legacy API mode (see [How to change API mode](https://microsoft.github.io/MIDI/kb/how-to-change-api-mode/));
  * [`UseWindowsMidiServices`](xref:Melanchall.DryWetMidi.Configuration.WindowsConfiguration.UseWindowsMidiServices) is set to `true` (the default value).
* **WinMM** – used in all other cases.

You can find out why Windows MIDI Services is not used via the [`WindowsMidiServicesStatus`](xref:Melanchall.DryWetMidi.Configuration.WindowsConfiguration.WindowsMidiServicesStatus) property.

The following table shows what API can be used depending on the Windows version:

| API | Windows 8.1, Windows 10, Windows 11 before 25H2 | Windows 11 25H2 and later (WinMM) | Windows 11 25H2 and later (Windows MIDI Services) |
| --- | :---: | :---: | :---: |
| [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) | ✔️ | ✔️ | ✔️ |
| [`OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint) | ✔️ | ✔️ | ✔️ |
| [`VirtualDevice`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice) | ❌ | ❌ | ✔️ <sup>1</sup> |
| [`EndpointsWatcher`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher) | ❌ | ❌ | ✔️ |
| [`HighPrecisionTickGenerator`](xref:Melanchall.DryWetMidi.Multimedia.HighPrecisionTickGenerator) | ✔️ | ✔️ | ✔️ |
| Access to an endpoint by multiple clients | ❌ | ❌ | ✔️ |

<sup>1</sup> The basic loopback transport of Windows MIDI Services must be available.

Windows Server follows the same rules as the Windows client version with the same build number. For example, Windows Server 2025 (build 26100) is below build 26200, so only WinMM is used there.

### macOS

DryWetMIDI uses Core MIDI on macOS. All the Multimedia API is available on all supported versions:

| API | macOS 10.15 and later (x64), macOS 11 and later (ARM64) |
| --- | :---: |
| [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) | ✔️ |
| [`OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint) | ✔️ |
| [`VirtualDevice`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice) | ✔️ |
| [`EndpointsWatcher`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher) | ✔️ |
| [`HighPrecisionTickGenerator`](xref:Melanchall.DryWetMidi.Multimedia.HighPrecisionTickGenerator) | ✔️ |
| Access to an endpoint by multiple clients | ✔️ |