---
uid: a_develop_migration_to_9
---

# Migration to 9.0.0

DryWetMIDI 9.0.0 contains a number of breaking changes compared to 8.x versions. This article lists them and explains how existing code should be updated. The most significant change is that the API for working with MIDI devices has been replaced with the API for working with MIDI **endpoints**.

If you use an AI assistant to write code with DryWetMIDI, keep in mind that it may have been trained on code for older versions of the library. If the generated code uses types like `InputDevice`, `OutputDevice` or `DevicesWatcher`, it targets the old API and must be updated as described below.

## Target frameworks

DryWetMIDI 9.0.0 targets `netstandard2.1`, `net5.0`, `net7.0`, `net8.0` and `net9.0`. Support for `netstandard2.0` and .NET Framework 4.5 (`net45`) has been dropped. If your project targets .NET Framework, you need to migrate it to a modern .NET version to use DryWetMIDI 9.0.0.

## MIDI devices → MIDI endpoints

A physical or virtual MIDI device can have multiple endpoints (for example, several inputs and outputs), and endpoints are what is actually used to send and receive MIDI data. The old naming called these endpoints "devices", which didn't reflect reality. In 9.0.0 all such types and members have been renamed to use the word **endpoint**. Information about the device an endpoint belongs to can be retrieved via the [`MidiEndpoint.GetDeviceInformation`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint.GetDeviceInformation) method.

Old types are still present in the library, but they are empty and marked as obsolete with error (see [OBS21](../../obsolete/obsolete.md#obs21)), so any code using them fails to compile with a message describing the replacement.

### Renamed types

| 8.x | 9.0.0 |
| --- | --- |
| `InputDevice` | [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint) |
| `OutputDevice` | [`OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint) |
| `MidiDevice` | [`MidiEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint) |
| `IInputDevice` | [`IInputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.IInputEndpoint) |
| `IOutputDevice` | [`IOutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.IOutputEndpoint) |
| `DevicesWatcher` | [`EndpointsWatcher`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher) |
| `DeviceAddedRemovedEventArgs` | [`EndpointAddedRemovedEventArgs`](xref:Melanchall.DryWetMidi.Multimedia.EndpointAddedRemovedEventArgs) |
| `DevicesConnector` | [`EndpointsConnector`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnector) |
| `DevicesConnectorUtilities` | [`EndpointsConnectorUtilities`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnectorUtilities) |
| `DevicesConnectorEventCallback` | [`EndpointsConnectorEventCallback`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnectorEventCallback) |
| `MidiDeviceException` | [`NativeApiException`](xref:Melanchall.DryWetMidi.Common.NativeApiException) |

[`VirtualDevice`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice) keeps its name since it represents a device indeed. But it's not an endpoint anymore (it was derived from `MidiDevice` before), it's a standalone disposable object which provides input and output endpoints.

### Renamed members

| 8.x | 9.0.0 |
| --- | --- |
| `Playback.OutputDevice` | [`Playback.OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.Playback.OutputEndpoint) |
| `Recording.InputDevice` | [`Recording.InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.Recording.InputEndpoint) |
| `VirtualDevice.InputDevice` | [`VirtualDevice.InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice.InputEndpoint) |
| `VirtualDevice.OutputDevice` | [`VirtualDevice.OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.VirtualDevice.OutputEndpoint) |
| `DevicesWatcher.DeviceAdded` | [`EndpointsWatcher.EndpointAdded`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher.EndpointAdded) |
| `DevicesWatcher.DeviceRemoved` | [`EndpointsWatcher.EndpointRemoved`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsWatcher.EndpointRemoved) |
| `DeviceAddedRemovedEventArgs.Device` | [`EndpointAddedRemovedEventArgs.Endpoint`](xref:Melanchall.DryWetMidi.Multimedia.EndpointAddedRemovedEventArgs.Endpoint) |
| `DevicesConnector.AreDevicesConnected` | [`EndpointsConnector.AreEndpointsConnected`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnector.AreEndpointsConnected) |
| `DevicesConnector.InputDevice` | [`EndpointsConnector.InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnector.InputEndpoint) |
| `DevicesConnector.OutputDevices` | [`EndpointsConnector.OutputEndpoints`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnector.OutputEndpoints) |

Parameters have been renamed too: methods like [`PlaybackUtilities.GetPlayback`](xref:Melanchall.DryWetMidi.Multimedia.PlaybackUtilities.GetPlayback*) and constructors of [`Playback`](xref:Melanchall.DryWetMidi.Multimedia.Playback) and [`Recording`](xref:Melanchall.DryWetMidi.Multimedia.Recording) now take `outputEndpoint` or `inputEndpoint` instead of `outputDevice` or `inputDevice`. If you use named arguments, update the names.

### Sending and receiving events

Old code:

```csharp
using var inputDevice = InputDevice.GetByName("MIDI In");
inputDevice.EventReceived += (_, e) => Console.WriteLine(e.Event);
inputDevice.StartEventsListening();

using var outputDevice = OutputDevice.GetByName("MIDI Out");
outputDevice.SendEvent(new NoteOnEvent());
```

New code:

```csharp
using var inputEndpoint = InputEndpoint.GetByName("MIDI In");
inputEndpoint.EventReceived += (_, e) => Console.WriteLine(e.Event);
inputEndpoint.StartEventsListening();

using var outputEndpoint = OutputEndpoint.GetByName("MIDI Out");
outputEndpoint.SendEvent(new NoteOnEvent());
```

[`MidiEventReceivedEventArgs`](xref:Melanchall.DryWetMidi.Multimedia.MidiEventReceivedEventArgs) now also provides the [`Timestamp`](xref:Melanchall.DryWetMidi.Multimedia.MidiEventReceivedEventArgs.Timestamp) property, and its constructor takes a timestamp along with an event. If you implement [`IInputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.IInputEndpoint) by yourself, you need to implement the new [`GetCurrentTimestamp`](xref:Melanchall.DryWetMidi.Multimedia.IInputEndpoint.GetCurrentTimestamp) method also.

### Enumerating endpoints

`GetByIndex` and `GetDevicesCount` methods have been removed. Use [`InputEndpoint.GetAll`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint.GetAll) / [`OutputEndpoint.GetAll`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint.GetAll) or [`InputEndpoint.GetByName`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint.GetByName(System.String)) / [`OutputEndpoint.GetByName`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint.GetByName(System.String)) instead. Endpoints also have the new [`Id`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint.Id) property:

```csharp
// Old code:
// var count = OutputDevice.GetDevicesCount();
// var outputDevice = OutputDevice.GetByIndex(0);

var outputEndpoints = OutputEndpoint.GetAll();
var count = outputEndpoints.Count;
var outputEndpoint = outputEndpoints.First();
```

### Device properties

`GetProperty` and `GetSupportedProperties` methods along with `InputDeviceProperty`, `OutputDeviceProperty`, `OutputDeviceOption` and `OutputDeviceTechnology` enums have been removed. Use [`MidiEndpoint.GetDeviceInformation`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint.GetDeviceInformation) to get information about the device an endpoint belongs to:

```csharp
var deviceInformation = inputEndpoint.GetDeviceInformation();
if (deviceInformation != null)
    Console.WriteLine($"{deviceInformation.Name} by {deviceInformation.Manufacturer}");
```

The method returns an instance of the [`DeviceInformation`](xref:Melanchall.DryWetMidi.Multimedia.DeviceInformation) class with the following properties: [`Id`](xref:Melanchall.DryWetMidi.Multimedia.DeviceInformation.Id), [`Name`](xref:Melanchall.DryWetMidi.Multimedia.DeviceInformation.Name), [`Manufacturer`](xref:Melanchall.DryWetMidi.Multimedia.DeviceInformation.Manufacturer), [`Model`](xref:Melanchall.DryWetMidi.Multimedia.DeviceInformation.Model) and [`DriverVersion`](xref:Melanchall.DryWetMidi.Multimedia.DeviceInformation.DriverVersion). Multiple endpoints can return information about the same device.

### Watching endpoints

Old code:

```csharp
DevicesWatcher.Instance.DeviceAdded += (_, e) => Console.WriteLine($"Added: {e.Device.Name}");
DevicesWatcher.Instance.DeviceRemoved += (_, e) => Console.WriteLine($"Removed: {e.Device.Name}");
```

New code:

```csharp
EndpointsWatcher.Instance.EndpointAdded += (_, e) => Console.WriteLine($"Added: {e.Endpoint.Name}");
EndpointsWatcher.Instance.EndpointRemoved += (_, e) => Console.WriteLine($"Removed: {e.Endpoint.Name}");
```

Please read the [Endpoints watcher](xref:a_dev_watcher) article to learn more.

### Connecting endpoints

Old code:

```csharp
var devicesConnector = inputDevice.Connect(outputDevice1, outputDevice2);
```

New code:

```csharp
var endpointsConnector = inputEndpoint.Connect(outputEndpoint1, outputEndpoint2);
```

The [`Connect`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnectorUtilities.Connect(Melanchall.DryWetMidi.Multimedia.IInputEndpoint,Melanchall.DryWetMidi.Multimedia.IOutputEndpoint[])) extension method now returns [`EndpointsConnector`](xref:Melanchall.DryWetMidi.Multimedia.EndpointsConnector). Please read the [Endpoints connector](xref:a_dev_connector) article to learn more.

### Virtual devices

Old code:

```csharp
using var virtualDevice = VirtualDevice.Create("MyDevice");
var inputDevice = virtualDevice.InputDevice;
var outputDevice = virtualDevice.OutputDevice;
```

New code:

```csharp
using var virtualDevice = VirtualDevice.Create("MyDevice");
var inputEndpoint = virtualDevice.InputEndpoint;
var outputEndpoint = virtualDevice.OutputEndpoint;
```

### Playback and recording

Old code:

```csharp
using var outputDevice = OutputDevice.GetByName("MIDI Out");
using var playback = midiFile.GetPlayback(outputDevice);
playback.Start();

using var inputDevice = InputDevice.GetByName("MIDI In");
using var recording = new Recording(TempoMap.Default, inputDevice);
```

New code:

```csharp
using var outputEndpoint = OutputEndpoint.GetByName("MIDI Out");
using var playback = midiFile.GetPlayback(outputEndpoint);
playback.Start();

using var inputEndpoint = InputEndpoint.GetByName("MIDI In");
using var recording = new Recording(TempoMap.Default, inputEndpoint);
```

### Exceptions

`MidiDeviceException` has been removed. Errors of the native API are now reported via [`NativeApiException`](xref:Melanchall.DryWetMidi.Common.NativeApiException) which provides [`MainErrorCode`](xref:Melanchall.DryWetMidi.Common.NativeApiException.MainErrorCode) and [`AdditionalErrorCode`](xref:Melanchall.DryWetMidi.Common.NativeApiException.AdditionalErrorCode) properties instead of the single `ErrorCode` one. If a feature is not supported on the current platform, [`FeatureNotAvailableException`](xref:Melanchall.DryWetMidi.Common.FeatureNotAvailableException) is thrown:

```csharp
// Old code:
// catch (MidiDeviceException ex) { Console.WriteLine(ex.ErrorCode); }

try
{
    outputEndpoint.SendEvent(new NoteOnEvent());
}
catch (NativeApiException ex)
{
    Console.WriteLine($"{ex.MainErrorCode} / {ex.AdditionalErrorCode}");
}
```

The same applies to [`TickGeneratorException`](xref:Melanchall.DryWetMidi.Multimedia.TickGeneratorException): the `ErrorCode` property has been replaced with [`MainErrorCode`](xref:Melanchall.DryWetMidi.Multimedia.TickGeneratorException.MainErrorCode) and [`AdditionalErrorCode`](xref:Melanchall.DryWetMidi.Multimedia.TickGeneratorException.AdditionalErrorCode) ones.

## Library configuration

The new [`Melanchall.DryWetMidi.Configuration`](xref:Melanchall.DryWetMidi.Configuration) namespace contains the [`LibraryConfiguration`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration) class which allows to check what native API is used ([`GetApiType`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.GetApiType)) and what features are available on the current platform:

* [`IsEndpointsWatcherApiAvailable`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.IsEndpointsWatcherApiAvailable);
* [`IsVirtualDeviceApiAvailable`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.IsVirtualDeviceApiAvailable);
* [`IsEndpointsMultiClientAccessAvailable`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.IsEndpointsMultiClientAccessAvailable).

Windows-specific settings are grouped in the [`WindowsConfiguration`](xref:Melanchall.DryWetMidi.Configuration.WindowsConfiguration) class available via the [`LibraryConfiguration.WindowsConfiguration`](xref:Melanchall.DryWetMidi.Configuration.LibraryConfiguration.WindowsConfiguration) property. For example, you can disable [Windows MIDI Services](https://microsoft.github.io/MIDI/) and force using the legacy WinMM API, or change sizes of buffers for receiving system exclusive events:

```csharp
LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = false;
LibraryConfiguration.WindowsConfiguration.SysExBufferSize = 4096;
```

Note that some settings must be changed before the first use of the MIDI devices API. Please see the documentation of the [`WindowsConfiguration`](xref:Melanchall.DryWetMidi.Configuration.WindowsConfiguration) class for details.

## Time and length

### BarBeatUtilities

The `BarBeatUtilities` class has been renamed to [`BarBeatTimeSpanUtilities`](xref:Melanchall.DryWetMidi.Interaction.BarBeatTimeSpanUtilities) (see [OBS22](../../obsolete/obsolete.md#obs22)):

```csharp
// Old code:
// var barLength = BarBeatUtilities.GetBarLength(0, tempoMap);

var barLength = BarBeatTimeSpanUtilities.GetBarLength(0, tempoMap);
```

### Bars and beats as fractional numbers

[`BarBeatTicksTimeSpan.Bars`](xref:Melanchall.DryWetMidi.Interaction.BarBeatTicksTimeSpan.Bars), [`BarBeatTicksTimeSpan.Beats`](xref:Melanchall.DryWetMidi.Interaction.BarBeatTicksTimeSpan.Beats) and [`BarBeatFractionTimeSpan.Bars`](xref:Melanchall.DryWetMidi.Interaction.BarBeatFractionTimeSpan.Bars) properties are of `double` type now (they were `long` before). Constructors of these classes take `double` values for bars and beats accordingly. If you assign the properties to `long` variables, you need to add explicit casts or change types of variables.

### Musical time span from double

The `DoubleToMusicalTimeSpanSettings` class has been removed. [`MusicalTimeSpan.FromDouble`](xref:Melanchall.DryWetMidi.Interaction.MusicalTimeSpan.FromDouble(System.Double,System.Double)) now takes an optional `epsilon` argument instead. If conversion is impossible, [`DoubleToMusicalTimeSpanParsingException`](xref:Melanchall.DryWetMidi.Interaction.DoubleToMusicalTimeSpanParsingException) is thrown.

### Searching objects at time

`LengthedObjectPart` enum and `StartAtTime`, `EndAtTime` and `AtTime` methods with the `matchBy` parameter have been removed (see [OBS20](../../obsolete/obsolete.md#obs20)). Use [`TimedObjectUtilities.AtTime`](xref:Melanchall.DryWetMidi.Interaction.TimedObjectUtilities.AtTime*) which takes time as [`ITimeSpan`](xref:Melanchall.DryWetMidi.Interaction.ITimeSpan), or [`TimedObjectUtilities.AtTimeRange`](xref:Melanchall.DryWetMidi.Interaction.TimedObjectUtilities.AtTimeRange*). To search by time in MIDI ticks, use [`MidiTimeSpan`](xref:Melanchall.DryWetMidi.Interaction.MidiTimeSpan):

```csharp
var objectsAtTime = timedObjects.AtTime(new MidiTimeSpan(1000), tempoMap);
```

## Parsing

`Parse` and `TryParse` methods of [`FourBitNumber`](xref:Melanchall.DryWetMidi.Common.FourBitNumber), [`SevenBitNumber`](xref:Melanchall.DryWetMidi.Common.SevenBitNumber), time span classes, [`TimeSpanUtilities`](xref:Melanchall.DryWetMidi.Interaction.TimeSpanUtilities), [`Note`](xref:Melanchall.DryWetMidi.MusicTheory.Note), [`Interval`](xref:Melanchall.DryWetMidi.MusicTheory.Interval), [`Octave`](xref:Melanchall.DryWetMidi.MusicTheory.Octave), [`Chord`](xref:Melanchall.DryWetMidi.MusicTheory.Chord), [`ChordProgression`](xref:Melanchall.DryWetMidi.MusicTheory.ChordProgression) and [`Scale`](xref:Melanchall.DryWetMidi.MusicTheory.Scale) take `ReadOnlySpan<char>` instead of `string` now. Since `string` is implicitly converted to `ReadOnlySpan<char>`, your source code will most likely compile without changes, but you need to recompile it against the new version of the library.

## Music theory

[`ScaleIntervals`](xref:Melanchall.DryWetMidi.MusicTheory.ScaleIntervals) fields and the [`ScaleIntervals.GetByName`](xref:Melanchall.DryWetMidi.MusicTheory.ScaleIntervals.GetByName(System.String)) method return `ICollection<Interval>` instead of `IEnumerable<Interval>`.

## Tools

* [`IBounds.GetBounds`](xref:Melanchall.DryWetMidi.Tools.IBounds.GetBounds(System.Int64,Melanchall.DryWetMidi.Interaction.TempoMap)) and [`ConstantBounds.GetBounds`](xref:Melanchall.DryWetMidi.Tools.ConstantBounds.GetBounds(System.Int64,Melanchall.DryWetMidi.Interaction.TempoMap)) return `(long, long)` value tuple instead of `Tuple<long, long>`. If you implement [`IBounds`](xref:Melanchall.DryWetMidi.Tools.IBounds), change the return type of your implementation.
* The public constructor of [`PartProcessingContext`](xref:Melanchall.DryWetMidi.Tools.PartProcessingContext) has been removed.

## Core

* [`MidiFile.TimeDivision`](xref:Melanchall.DryWetMidi.Core.MidiFile.TimeDivision) can't be set to `null` anymore.
* `ChunkTypesCollection.TryGetId`, `ChunkTypesCollection.TryGetType`, `EventTypesCollection.TryGetStatusByte` and `EventTypesCollection.TryGetType` methods are not public anymore.
* `MetaEvent.GetStandardMetaEventStatusBytes`, `MidiChunk.GetStandardChunkIds` and `NoteEventUtilities.IsNoteOnCorrespondToNoteOff` methods have been removed.
* `GetObjectData` methods have been removed from all exceptions of the library since binary serialization is obsolete in .NET.
* If you implement [custom chunks](xref:a_custom_chunk) or [custom meta events](xref:a_custom_meta_event), you need to implement the new asynchronous `ReadContentAsync` and `WriteContentAsync` methods along with synchronous ones.
* The new [`ReadingSettings.MaxMemorySize`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxMemorySize) property allows to limit memory used for reading a MIDI file. If the limit is exceeded, [`MidiFileTooLargeException`](xref:Melanchall.DryWetMidi.Core.MidiFileTooLargeException) is thrown. Also too large variable-length quantity numbers now cause [`VlqNumberOverflowException`](xref:Melanchall.DryWetMidi.Core.VlqNumberOverflowException).
* New [`ReadingSettings`](xref:Melanchall.DryWetMidi.Core.ReadingSettings) properties allow to protect against malicious files (MIDI bombs): [`MaxEventsCountPerTrackChunk`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxEventsCountPerTrackChunk), [`MaxEventsCount`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxEventsCount), [`MaxChunksCount`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxChunksCount), [`MaxBytesToRead`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxBytesToRead), [`MaxEventDataSize`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxEventDataSize) and [`MaxDeltaTime`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxDeltaTime). If a limit is exceeded, a dedicated exception is thrown: [`TooManyEventsInTrackChunkException`](xref:Melanchall.DryWetMidi.Core.TooManyEventsInTrackChunkException), [`TooManyEventsException`](xref:Melanchall.DryWetMidi.Core.TooManyEventsException), [`TooManyChunksException`](xref:Melanchall.DryWetMidi.Core.TooManyChunksException), [`TooManyBytesToReadException`](xref:Melanchall.DryWetMidi.Core.TooManyBytesToReadException), [`EventDataTooLargeException`](xref:Melanchall.DryWetMidi.Core.EventDataTooLargeException) or [`DeltaTimeTooLargeException`](xref:Melanchall.DryWetMidi.Core.DeltaTimeTooLargeException). All limits are disabled by default.

## Asynchronous API

9.0.0 introduces asynchronous counterparts for I/O operations, for example, [`MidiFile.ReadAsync`](xref:Melanchall.DryWetMidi.Core.MidiFile.ReadAsync*) and [`MidiFile.WriteAsync`](xref:Melanchall.DryWetMidi.Core.MidiFile.WriteAsync*). This is not a breaking change, but you may want to use the new methods in asynchronous code:

```csharp
var midiFile = await MidiFile.ReadAsync("Song.mid", cancellationToken: cancellationToken);
```
