API to work with MIDI devices has been replaced with API to work with MIDI endpoints. A MIDI device can have multiple endpoints, and endpoints are what is actually used to send and receive MIDI data. So `InputDevice` became [`InputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.InputEndpoint), `OutputDevice` became [`OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.OutputEndpoint), and so on. Information about a device an endpoint belongs to can be retrieved via the [`MidiEndpoint.GetDeviceInformation`](xref:Melanchall.DryWetMidi.Multimedia.MidiEndpoint.GetDeviceInformation) method.

Old types are kept in the library only to report their replacements at compile time. Any usage of them causes a compilation error. Here is how the code should be changed:

```csharp
// Old code:
// using var outputDevice = OutputDevice.GetByName("MIDI Out");
// var playback = midiFile.GetPlayback(outputDevice);

using var outputEndpoint = OutputEndpoint.GetByName("MIDI Out");
var playback = midiFile.GetPlayback(outputEndpoint);
```

Members referring to devices have been renamed too, for example, `Playback.OutputDevice` became [`Playback.OutputEndpoint`](xref:Melanchall.DryWetMidi.Multimedia.Playback.OutputEndpoint). Please see the [Migration to 9.0.0](xref:a_develop_migration_to_9) article for the full list of changes.
