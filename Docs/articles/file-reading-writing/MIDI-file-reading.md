---
uid: a_file_reading
---

# MIDI file reading

The simplest code for MIDI file reading is:

```csharp
var file = MidiFile.Read("Some great song.mid");
```

After that you have an instance of the [`MidiFile`](xref:Melanchall.DryWetMidi.Core.MidiFile). Its [`Chunks`](xref:Melanchall.DryWetMidi.Core.MidiFile.Chunks) property returns a collection of chunks within the MIDI file read. Using this collection, you can manage chunks (add new, delete existing one and so on).

MIDI file reading process can be finely adjusted via [`ReadingSettings`](xref:Melanchall.DryWetMidi.Core.ReadingSettings). For example, if you want to abort reading on unknown chunk (about reading custom chunks see [Custom chunks](xref:a_custom_chunk) article), you can set corresponding policy:

```csharp
var file = MidiFile.Read("Some great song.mid", new ReadingSettings
{
    UnknownChunkIdPolicy = UnknownChunkIdPolicy.Abort
});
```

`ReadingSettings` has a lot of useful properties. You can read documentation on all of them to learn how you can adjust MIDI file reading.

## Asynchronous reading

Use [`MidiFile.ReadAsync`](xref:Melanchall.DryWetMidi.Core.MidiFile.ReadAsync*) to await file or stream I/O. Like [`MidiFile.Read`](xref:Melanchall.DryWetMidi.Core.MidiFile.Read*), it constructs a complete [`MidiFile`](xref:Melanchall.DryWetMidi.Core.MidiFile) in memory before returning; it does not yield chunks or events lazily. For token-by-token processing, see [Lazy reading/writing](xref:a_file_lazy_reading_writing).

Read a file with cancellation:

```csharp
using (var cancellation = new CancellationTokenSource())
{
    cancellation.CancelAfter(TimeSpan.FromSeconds(10));

    var file = await MidiFile.ReadAsync(
        "input.mid",
        settings: new ReadingSettings
        {
            UnknownChunkIdPolicy = UnknownChunkIdPolicy.Abort
        },
        cancellationToken: cancellation.Token);
}
```

File-path overloads own and dispose their streams. Stream overloads leave caller-supplied streams open on completion or failure, so dispose them separately. Cancellation is cooperative and raises `OperationCanceledException`; it cannot interrupt arbitrary synchronous custom chunk or event code. Parsing still uses CPU time, and asynchronous I/O does not move all work to a background thread. Custom chunks and meta events must implement their asynchronous content methods; an override that throws `NotSupportedException` makes asynchronous reading fail when that object is reached. See [Custom chunks](xref:a_custom_chunk) and [Custom meta events](xref:a_custom_meta_event) for asynchronous and synchronous-execution examples.

## Non-seekable streams

[`MidiFile.Read`](xref:Melanchall.DryWetMidi.Core.MidiFile.Read(System.IO.Stream,Melanchall.DryWetMidi.Core.ReadingSettings)), [`MidiFile.ReadAsync`](xref:Melanchall.DryWetMidi.Core.MidiFile.ReadAsync(System.IO.Stream,Melanchall.DryWetMidi.Core.ReadingSettings,System.Threading.CancellationToken)), and the lazy readers support readable streams without seeking or length information. Such streams are common with network responses; for example, a web request can provide a stream for downloaded MIDI data. Whether a particular response stream supports seeking depends on the provider.

A typical example is a response stream returned by `HttpClient.GetStreamAsync`:

```csharp
using var client = new HttpClient();
using var stream = await client.GetStreamAsync("https://example.com/song.mid");
var midiFile = await MidiFile.ReadAsync(stream);
```

When using a non-seekable stream, only recently read bytes can be revisited. [`ReaderSettings.NonSeekableStreamBufferSize`](xref:Melanchall.DryWetMidi.Core.ReaderSettings.NonSeekableStreamBufferSize) controls how many bytes are available for this replay. [`ReaderSettings.BufferingPolicy`](xref:Melanchall.DryWetMidi.Core.ReaderSettings.BufferingPolicy) is ignored for these streams, including when set to `BufferAllData`.

When using [`MidiReader`](xref:Melanchall.DryWetMidi.Core.MidiReader) directly, `Length` will return `long.MaxValue`, which means the length is unknown. Use `EndReached` or [`EndReachedAsync`](xref:Melanchall.DryWetMidi.Core.MidiReader.EndReachedAsync(System.Threading.CancellationToken)) to check whether the end of stream (EOF) has been reached. This check may read one byte from the stream, but does not change `Position`. Moving back farther than the available replay data throws `InvalidOperationException`.

[`MidiFile.Read`](xref:Melanchall.DryWetMidi.Core.MidiFile.Read*) loads the complete file into memory. To process a file without keeping the whole file in memory, use [lazy reading](xref:a_file_lazy_reading_writing).

## Reading limits

A malicious MIDI file (so-called MIDI bomb) can be crafted to consume huge amounts of memory or CPU time while being read, for example, by declaring a track chunk with millions of tiny events or by an endless stream of data. To protect your application, especially when you read files from untrusted sources, use the following properties of [`ReadingSettings`](xref:Melanchall.DryWetMidi.Core.ReadingSettings) (all of them are `null` by default which means no limit):

* [`MaxMemorySize`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxMemorySize) – max estimated size in bytes the file being read is allowed to occupy in memory; [`MidiFileTooLargeException`](xref:Melanchall.DryWetMidi.Core.MidiFileTooLargeException) is thrown if the limit is exceeded;
* [`MaxEventsCountPerTrackChunk`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxEventsCountPerTrackChunk) – max count of events in a single track chunk; [`TooManyEventsInTrackChunkException`](xref:Melanchall.DryWetMidi.Core.TooManyEventsInTrackChunkException) is thrown if the limit is exceeded;
* [`MaxEventsCount`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxEventsCount) – max count of events in the entire file; [`TooManyEventsException`](xref:Melanchall.DryWetMidi.Core.TooManyEventsException) is thrown if the limit is exceeded;
* [`MaxChunksCount`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxChunksCount) – max count of chunks (header chunk and skipped chunks are not counted); [`TooManyChunksException`](xref:Melanchall.DryWetMidi.Core.TooManyChunksException) is thrown if the limit is exceeded;
* [`MaxBytesToRead`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxBytesToRead) – max count of bytes to read from the stream starting from its initial position; [`TooManyBytesToReadException`](xref:Melanchall.DryWetMidi.Core.TooManyBytesToReadException) is thrown if the limit is exceeded;
* [`MaxEventDataSize`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxEventDataSize) – max declared data size of a meta or system exclusive event; [`EventDataTooLargeException`](xref:Melanchall.DryWetMidi.Core.EventDataTooLargeException) is thrown if the limit is exceeded;
* [`MaxDeltaTime`](xref:Melanchall.DryWetMidi.Core.ReadingSettings.MaxDeltaTime) – max delta-time of an event; [`DeltaTimeTooLargeException`](xref:Melanchall.DryWetMidi.Core.DeltaTimeTooLargeException) is thrown if the limit is exceeded.

```csharp
var midiFile = MidiFile.Read("Song.mid", new ReadingSettings
{
    MaxEventsCount = 1_000_000,
    MaxBytesToRead = 10 * 1024 * 1024,
    MaxEventDataSize = 64 * 1024,
});
```

`MaxBytesToRead`, `MaxEventDataSize` and `MaxDeltaTime` are also applied to [lazy reading](xref:Melanchall.DryWetMidi.Core.MidiFile.ReadLazy*).

## Reading corrupted files

DryWetMIDI allows to read MIDI files with various violations of [SMF](https://midi.org/standard-midi-files-specification) standard. Example below shows how to read a MIDI file with different errors:

```csharp
var file = MidiFile.Read("Some great song.mid", new ReadingSettings
{
    InvalidChannelEventParameterValuePolicy = InvalidChannelEventParameterValuePolicy.ReadValid,
    InvalidChunkSizePolicy = InvalidChunkSizePolicy.Ignore,
    InvalidMetaEventParameterValuePolicy = InvalidMetaEventParameterValuePolicy.SnapToLimits,
    MissedEndOfTrackPolicy = MissedEndOfTrackPolicy.Ignore,
    NoHeaderChunkPolicy = NoHeaderChunkPolicy.Ignore,
    NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore,
    UnexpectedTrackChunksCountPolicy = UnexpectedTrackChunksCountPolicy.Ignore,
    UnknownChannelEventPolicy = UnknownChannelEventPolicy.SkipStatusByteAndOneDataByte,
    UnknownChunkIdPolicy = UnknownChunkIdPolicy.ReadAsUnknownChunk,
    UnknownFileFormatPolicy = UnknownFileFormatPolicy.Ignore,
});
```

Please read more about these properties in the API section to learn about what options are available to handle each error. If some policies are set to `Abort`, an instance of corresponding exception will be thrown. Types of all such exceptions are derived from [`MidiException`](xref:Melanchall.DryWetMidi.Common.MidiException) and listed in the _Exceptions_ section of `Read` methods ([by file path](xref:Melanchall.DryWetMidi.Core.MidiFile.Read(System.String,Melanchall.DryWetMidi.Core.ReadingSettings)) or [by stream](xref:Melanchall.DryWetMidi.Core.MidiFile.Read(System.IO.Stream,Melanchall.DryWetMidi.Core.ReadingSettings))) on API documentation.