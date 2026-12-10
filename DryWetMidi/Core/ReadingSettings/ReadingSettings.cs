using System.ComponentModel;
using System.Text;
using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// Settings according to which MIDI data should be read.
    /// </summary>
    public class ReadingSettings
    {
        #region Fields

        private UnexpectedTrackChunksCountPolicy _unexpectedTrackChunksCountPolicy = UnexpectedTrackChunksCountPolicy.Ignore;
        private ExtraTrackChunkPolicy _extraTrackChunkPolicy = ExtraTrackChunkPolicy.Read;
        private UnknownChunkIdPolicy _unknownChunkIdPolicy = UnknownChunkIdPolicy.ReadAsUnknownChunk;
        private MissedEndOfTrackPolicy _missedEndOfTrackPolicy = MissedEndOfTrackPolicy.Ignore;
        private SilentNoteOnPolicy _silentNoteOnPolicy = SilentNoteOnPolicy.NoteOff;
        private InvalidChunkSizePolicy _invalidChunkSizePolicy = InvalidChunkSizePolicy.Abort;
        private UnknownFileFormatPolicy _unknownFileFormatPolicy = UnknownFileFormatPolicy.Ignore;
        private UnknownChannelEventPolicy _unknownChannelEventPolicy = UnknownChannelEventPolicy.Abort;
        private InvalidChannelEventParameterValuePolicy _invalidChannelEventParameterValuePolicy = InvalidChannelEventParameterValuePolicy.Abort;
        private InvalidMetaEventParameterValuePolicy _invalidMetaEventParameterValuePolicy = InvalidMetaEventParameterValuePolicy.Abort;
        private InvalidSystemCommonEventParameterValuePolicy _invalidSystemCommonEventParameterValuePolicy = InvalidSystemCommonEventParameterValuePolicy.Abort;
        private NotEnoughBytesPolicy _notEnoughBytesPolicy = NotEnoughBytesPolicy.Abort;
        private NoHeaderChunkPolicy _noHeaderChunkPolicy = NoHeaderChunkPolicy.Abort;
        private ZeroLengthDataPolicy _zeroLengthDataPolicy = ZeroLengthDataPolicy.ReadAsEmptyObject;
        private EndOfTrackStoringPolicy _endOfTrackStoringPolicy = EndOfTrackStoringPolicy.Omit;

        private int? _maxEventsCountPerTrackChunk;
        private int? _maxEventsCount;
        private int? _maxChunksCount;
        private long? _maxBytesToRead;
        private int? _maxEventDataSize;
        private long? _maxDeltaTime;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets a value indicating whether the reading engine should stop or not when
        /// the count of read chunks is equal to the value defined in a file's header. The
        /// default value is <c>false</c> which means all chunks will be read.
        /// </summary>
        /// <seealso cref="UnexpectedTrackChunksCountPolicy"/>
        public bool StopReadingOnExpectedTrackChunksCountReached { get; set; }

        /// <summary>
        /// Gets or sets the reading engine's reaction to an unexpected number of track chunks. The default is
        /// <see cref="UnexpectedTrackChunksCountPolicy.Ignore"/>.
        /// </summary>
        /// <remarks>
        /// <para>This policy applies if the actual number of track chunks is less than or greater than
        /// the number of tracks specified in the file's header chunk. If <see cref="UnexpectedTrackChunksCountPolicy.Abort"/>
        /// is used, an instance of the <see cref="UnexpectedTrackChunksCountException"/> will be thrown if
        /// the number of track chunks is unexpected.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public UnexpectedTrackChunksCountPolicy UnexpectedTrackChunksCountPolicy
        {
            get { return _unexpectedTrackChunksCountPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _unexpectedTrackChunksCountPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets the reading engine's reaction to a new track chunk when the number of track chunks already read
        /// is greater than or equal to the number declared in the file's header chunk.
        /// The default is <see cref="ExtraTrackChunkPolicy.Read"/>.
        /// </summary>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public ExtraTrackChunkPolicy ExtraTrackChunkPolicy
        {
            get { return _extraTrackChunkPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _extraTrackChunkPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on chunk with unknown ID. The default
        /// is <see cref="UnknownChunkIdPolicy.ReadAsUnknownChunk"/>.
        /// </summary>
        /// <remarks>
        /// <para>If <see cref="UnknownChunkIdPolicy.Abort"/> is used, an instance of the
        /// <see cref="UnknownChunkException"/> will be thrown if a chunk to be read has unknown ID.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public UnknownChunkIdPolicy UnknownChunkIdPolicy
        {
            get { return _unknownChunkIdPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _unknownChunkIdPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on missed <c>End Of Track</c> event.
        /// The default is <see cref="MissedEndOfTrackPolicy.Ignore"/>.
        /// </summary>
        /// <remarks>
        /// <para>If <see cref="MissedEndOfTrackPolicy.Abort"/> is used, an instance of the
        /// <see cref="MissedEndOfTrackEventException"/> will be thrown if track chunk
        /// doesn't end with <c>End Of Track</c> event. Although this event is not optional and
        /// therefore missing of it must be treated as error, you can try to read a track chunk
        /// relying only on the chunk's size declared in its header.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public MissedEndOfTrackPolicy MissedEndOfTrackPolicy
        {
            get { return _missedEndOfTrackPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _missedEndOfTrackPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on <c>Note On</c> events with velocity of zero.
        /// The default is <see cref="SilentNoteOnPolicy.NoteOff"/>.
        /// </summary>
        /// <remarks>
        /// <para>Although it is recommended to treat silent <c>Note On</c> event as <c>Note Off</c> you can turn
        /// this behavior off to get original event stored in a MIDI file.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public SilentNoteOnPolicy SilentNoteOnPolicy
        {
            get { return _silentNoteOnPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _silentNoteOnPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on difference between actual chunk's size and
        /// the one declared in its header. The default is <see cref="InvalidChunkSizePolicy.Abort"/>.
        /// </summary>
        /// <remarks>
        /// <para>If <see cref="InvalidChunkSizePolicy.Abort"/> is used, an instance of the
        /// <see cref="InvalidChunkSizeException"/> will be thrown if actual chunk's size differs from
        /// the one declared in chunk's header.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public InvalidChunkSizePolicy InvalidChunkSizePolicy
        {
            get { return _invalidChunkSizePolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _invalidChunkSizePolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on unknown file format stored in a header chunk.
        /// The default is <see cref="UnknownFileFormatPolicy.Ignore"/>.
        /// </summary>
        /// <remarks>
        /// <para>If <see cref="UnknownFileFormatPolicy.Abort"/> is used, an instance of the
        /// <see cref="UnknownFileFormatException"/> will be thrown if file format stored in a header
        /// chunk doesn't belong to values defined by the <see cref="MidiFileFormat"/> enumeration.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public UnknownFileFormatPolicy UnknownFileFormatPolicy
        {
            get { return _unknownFileFormatPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _unknownFileFormatPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on unknown channel event. The default is
        /// <see cref="UnknownChannelEventPolicy.Abort"/>.
        /// </summary>
        /// <remarks>
        /// <para>If <see cref="UnknownChannelEventPolicy.Abort"/> is used, an instance of the
        /// <see cref="UnknownChannelEventException"/> will be thrown if channel event has unknown status byte.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public UnknownChannelEventPolicy UnknownChannelEventPolicy
        {
            get { return _unknownChannelEventPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _unknownChannelEventPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets a callback used to read unknown channel event if <see cref="UnknownChannelEventPolicy"/>
        /// set to <see cref="UnknownChannelEventPolicy.UseCallback"/>.
        /// </summary>
        public UnknownChannelEventCallback? UnknownChannelEventCallback { get; set; }

        /// <summary>
        /// Gets or sets reaction of the reading engine on invalid value of a channel event's
        /// parameter value. The default is <see cref="InvalidChannelEventParameterValuePolicy.Abort"/>.
        /// </summary>
        /// <remarks>
        /// <para>Valid values are 0-127 so, for example, 128 is the invalid one
        /// and will be processed according to this policy. If <see cref="InvalidChannelEventParameterValuePolicy.Abort"/>
        /// is used, an instance of the <see cref="InvalidChannelEventParameterValueException"/> will be thrown if
        /// event's parameter value just read is invalid.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public InvalidChannelEventParameterValuePolicy InvalidChannelEventParameterValuePolicy
        {
            get { return _invalidChannelEventParameterValuePolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _invalidChannelEventParameterValuePolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on invalid value of a meta event's
        /// parameter value. The default is <see cref="InvalidMetaEventParameterValuePolicy.Abort"/>.
        /// </summary>
        /// <remarks>
        /// <para>For example, 255 is the invalid value for the <see cref="KeySignatureEvent.Scale"/>
        /// and will be processed according to this policy. If <see cref="InvalidMetaEventParameterValuePolicy.Abort"/>
        /// is used, an instance of the <see cref="InvalidMetaEventParameterValueException"/> will be thrown if event's
        /// parameter value just read is invalid.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public InvalidMetaEventParameterValuePolicy InvalidMetaEventParameterValuePolicy
        {
            get { return _invalidMetaEventParameterValuePolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _invalidMetaEventParameterValuePolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on invalid value of a system common event's
        /// parameter value. The default is <see cref="InvalidSystemCommonEventParameterValuePolicy.Abort"/>.
        /// </summary>
        /// <remarks>
        /// <para>For example, 255 is the invalid value for the <see cref="SongSelectEvent.Number"/>
        /// and will be processed according to this policy. If <see cref="InvalidSystemCommonEventParameterValuePolicy.Abort"/>
        /// is used, an instance of the <see cref="InvalidSystemCommonEventParameterValueException"/> will be thrown if event's
        /// parameter value just read is invalid.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public InvalidSystemCommonEventParameterValuePolicy InvalidSystemCommonEventParameterValuePolicy
        {
            get { return _invalidSystemCommonEventParameterValuePolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _invalidSystemCommonEventParameterValuePolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on lack of bytes in the underlying stream
        /// that are needed to read MIDI data (for example, DWORD requires 4 bytes available).
        /// The default is <see cref="NotEnoughBytesPolicy.Abort"/>.
        /// </summary>
        /// <remarks>
        /// <para>If <see cref="NotEnoughBytesPolicy.Abort"/> is used, an instance of the
        /// <see cref="NotEnoughBytesException"/> will be thrown if the reader's underlying stream doesn't
        /// have enough bytes to read MIDI data.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public NotEnoughBytesPolicy NotEnoughBytesPolicy
        {
            get { return _notEnoughBytesPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _notEnoughBytesPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on missing of the header chunk in the MIDI file.
        /// The default is <see cref="NoHeaderChunkPolicy.Abort"/>.
        /// </summary>
        /// <remarks>
        /// <para>If <see cref="NoHeaderChunkPolicy.Abort"/> is used, an instance of the
        /// <see cref="NoHeaderChunkException"/> will be thrown if the MIDI file doesn't contain the header chunk.</para>
        /// </remarks>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public NoHeaderChunkPolicy NoHeaderChunkPolicy
        {
            get { return _noHeaderChunkPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _noHeaderChunkPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets collection of custom chunks types.
        /// </summary>
        /// <remarks>
        /// <para>Types within this collection must be derived from the <see cref="MidiChunk"/>
        /// class and have parameterless constructor. No exception will be thrown if some types don't meet
        /// these requirements.</para>
        /// </remarks>
        public ChunkTypesCollection? CustomChunkTypes { get; set; }

        /// <summary>
        /// Gets or sets collection of custom meta events types.
        /// </summary>
        /// <remarks>
        /// <para>Types within this collection must be derived from the <see cref="MetaEvent"/>
        /// class and have parameterless constructor. No exception will be thrown
        /// if some types don't meet these requirements.</para>
        /// </remarks>
        public EventTypesCollection? CustomMetaEventTypes { get; set; }

        /// <summary>
        /// Gets or sets the maximum estimated size in bytes that a <see cref="MidiFile"/> being read is
        /// allowed to occupy in memory. If the estimate exceeds the value while reading,
        /// <see cref="MidiFileTooLargeException"/> is thrown. The default is <c>null</c> which means no limit.
        /// </summary>
        /// <remarks>
        /// <para>The size is calculated from the objects (chunks, events, strings, arrays, backing arrays of
        /// collections) created during reading, so it can be much greater than the size of the data in the input
        /// stream. Applies to <see cref="MidiFile.Read(System.IO.Stream, ReadingSettings)"/> and its overloads.</para>
        /// <para>Accuracy: the estimated size of a file is within ±5% of the memory actually occupied by
        /// the <see cref="MidiFile"/> for built-in chunks and events (verified on 64-bit .NET 5 to .NET 10, where
        /// measured values are between -2% and +2.2%). Memory used by the reading process itself (buffers,
        /// temporary objects) is not counted. Chunks and events of custom types are measured by inspecting
        /// their fields, so the estimate is accurate as long as the objects they reference are not shared
        /// with other objects.</para>
        /// <para>Performance: tracking the size makes reading slower. For built-in events with a small
        /// payload the overhead is about 5-10% of reading time (1-15% on the files used for measurement);
        /// for events with larger payloads it can reach tens of percent. Custom meta events and custom
        /// chunks are measured via reflection and reading them can be several times slower. Leave
        /// the property <c>null</c> if the limit is not needed.</para>
        /// </remarks>
        public long? MaxMemorySize { get; set; }

        /// <summary>
        /// Gets or sets the maximum count of events a single track chunk being read is allowed to contain.
        /// If the count is exceeded, <see cref="TooManyEventsInTrackChunkException"/> is thrown.
        /// The default is <c>null</c> which means no limit.
        /// </summary>
        /// <remarks>
        /// <para>Only events stored in the <see cref="TrackChunk.Events"/> are counted, so events
        /// skipped according to the policies of the settings are not taken into account.
        /// Applies to <see cref="MidiFile.Read(System.IO.Stream, ReadingSettings)"/>,
        /// <see cref="MidiFile.ReadAsync(System.IO.Stream, ReadingSettings, System.Threading.CancellationToken)"/>
        /// and their overloads.</para>
        /// <para>Since a file can contain many track chunks, use <see cref="MaxEventsCount"/> to limit
        /// the total count of events in a file.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">Value is negative.</exception>
        public int? MaxEventsCountPerTrackChunk
        {
            get { return _maxEventsCountPerTrackChunk; }
            set
            {
                if (value != null)
                    ThrowIfArgument.IsNegative(nameof(value), value.Value, "Value is negative.");

                _maxEventsCountPerTrackChunk = value;
            }
        }

        /// <summary>
        /// Gets or sets the maximum total count of events all track chunks of a file being read are allowed
        /// to contain. If the count is exceeded, <see cref="TooManyEventsException"/> is thrown.
        /// The default is <c>null</c> which means no limit.
        /// </summary>
        /// <remarks>
        /// <para>Only events stored in the <see cref="TrackChunk.Events"/> are counted, so events
        /// skipped according to the policies of the settings are not taken into account.
        /// Applies to <see cref="MidiFile.Read(System.IO.Stream, ReadingSettings)"/>,
        /// <see cref="MidiFile.ReadAsync(System.IO.Stream, ReadingSettings, System.Threading.CancellationToken)"/>
        /// and their overloads.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">Value is negative.</exception>
        public int? MaxEventsCount
        {
            get { return _maxEventsCount; }
            set
            {
                if (value != null)
                    ThrowIfArgument.IsNegative(nameof(value), value.Value, "Value is negative.");

                _maxEventsCount = value;
            }
        }

        /// <summary>
        /// Gets or sets the maximum count of chunks a file being read is allowed to contain.
        /// If the count is exceeded, <see cref="TooManyChunksException"/> is thrown.
        /// The default is <c>null</c> which means no limit.
        /// </summary>
        /// <remarks>
        /// <para>Only chunks stored in the <see cref="MidiFile.Chunks"/> are counted, so the header chunk
        /// and chunks skipped according to <see cref="UnknownChunkIdPolicy"/> or <see cref="ExtraTrackChunkPolicy"/>
        /// are not taken into account. The exception is thrown before the content of an extra chunk is read.
        /// Applies to <see cref="MidiFile.Read(System.IO.Stream, ReadingSettings)"/>,
        /// <see cref="MidiFile.ReadAsync(System.IO.Stream, ReadingSettings, System.Threading.CancellationToken)"/>
        /// and their overloads.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">Value is negative.</exception>
        public int? MaxChunksCount
        {
            get { return _maxChunksCount; }
            set
            {
                if (value != null)
                    ThrowIfArgument.IsNegative(nameof(value), value.Value, "Value is negative.");

                _maxChunksCount = value;
            }
        }

        /// <summary>
        /// Gets or sets the maximum count of bytes of the input stream that are allowed to be processed
        /// (read or skipped) while reading MIDI data. If the count is exceeded, <see cref="TooManyBytesToReadException"/>
        /// is thrown. The default is <c>null</c> which means no limit.
        /// </summary>
        /// <remarks>
        /// <para>Bytes are counted from the position of the stream at the moment reading starts. Data skipped
        /// according to the policies of the settings (for example, unknown chunks or extra track chunks)
        /// is counted too. If a chunk or an event declares data going beyond the limit, the exception is thrown
        /// before the data is processed. For a seekable stream, data beyond the end of the stream is not counted.</para>
        /// <para>Unlike <see cref="MaxMemorySize"/>, the limit bounds the time of reading, including
        /// reading from non-seekable streams which can provide an endless sequence of bytes.</para>
        /// <para>Applies to <see cref="MidiFile.Read(System.IO.Stream, ReadingSettings)"/>,
        /// <see cref="MidiFile.ReadAsync(System.IO.Stream, ReadingSettings, System.Threading.CancellationToken)"/>,
        /// <see cref="MidiFile.ReadLazy(System.IO.Stream, ReadingSettings)"/> and their overloads.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">Value is negative.</exception>
        public long? MaxBytesToRead
        {
            get { return _maxBytesToRead; }
            set
            {
                if (value != null)
                    ThrowIfArgument.IsNegative(nameof(value), value.Value, "Value is negative.");

                _maxBytesToRead = value;
            }
        }

        /// <summary>
        /// Gets or sets the maximum size in bytes of the data of a system exclusive or meta event being read.
        /// If the size declared by an event exceeds the value, <see cref="EventDataTooLargeException"/> is thrown.
        /// The default is <c>null</c> which means no limit.
        /// </summary>
        /// <remarks>
        /// <para>The size is the length of the event's data declared in the MIDI data, so the exception is thrown
        /// before the data is read. The limit applies to all meta events, including custom and unknown ones.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">Value is negative.</exception>
        public int? MaxEventDataSize
        {
            get { return _maxEventDataSize; }
            set
            {
                if (value != null)
                    ThrowIfArgument.IsNegative(nameof(value), value.Value, "Value is negative.");

                _maxEventDataSize = value;
            }
        }

        /// <summary>
        /// Gets or sets the maximum delta-time of an event being read from a track chunk.
        /// If the delta-time of an event exceeds the value, <see cref="DeltaTimeTooLargeException"/> is thrown.
        /// The default is <c>null</c> which means no limit.
        /// </summary>
        /// <remarks>
        /// <para>Delta-times are read as 64-bit numbers, so a file can contain values much greater than
        /// the maximum allowed by the Standard MIDI Files specification (<c>0x0FFFFFFF</c>). Sum of such
        /// delta-times can overflow absolute times of events calculated after reading. Delta-times of
        /// all events in track chunks are checked, including events skipped according to the policies of the settings.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">Value is negative.</exception>
        public long? MaxDeltaTime
        {
            get { return _maxDeltaTime; }
            set
            {
                if (value != null)
                    ThrowIfArgument.IsNegative(nameof(value), value.Value, "Value is negative.");

                _maxDeltaTime = value;
            }
        }

        /// <summary>
        /// Gets or sets an <see cref="Encoding"/> that will be used to read the text of a
        /// text-based meta event. The default is <see cref="Encoding.ASCII"/>.
        /// If the property is set to <c>null</c>, the default value will be used.
        /// </summary>
        /// <remarks>
        /// <para>Value of this property will be used only if <see cref="DecodeTextCallback"/> is not set.</para>
        /// </remarks>
        public Encoding TextEncoding { get; set; } = SmfConstants.DefaultTextEncoding;

        /// <summary>
        /// Gets or sets a callback used to decode a string from the specified bytes during reading a text-based
        /// meta event's text. The default is <c>null</c>.
        /// </summary>
        /// <remarks>
        /// <para>If callback is not set, <see cref="TextEncoding"/> will be used.</para>
        /// </remarks>
        public DecodeTextCallback? DecodeTextCallback { get; set; }

        /// <summary>
        /// Gets or sets reaction of the reading engine on zero-length objects such as strings or arrays.
        /// The default is <see cref="ZeroLengthDataPolicy.ReadAsEmptyObject"/>.
        /// </summary>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public ZeroLengthDataPolicy ZeroLengthDataPolicy
        {
            get { return _zeroLengthDataPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _zeroLengthDataPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets reaction of the reading engine on End Of Track event encountered.
        /// The default is <see cref="EndOfTrackStoringPolicy.Omit"/>.
        /// </summary>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="value"/> specified an invalid value.</exception>
        public EndOfTrackStoringPolicy EndOfTrackStoringPolicy
        {
            get { return _endOfTrackStoringPolicy; }
            set
            {
                ThrowIfArgument.IsInvalidEnumValue(nameof(value), value);

                _endOfTrackStoringPolicy = value;
            }
        }

        /// <summary>
        /// Gets or sets settings according to which <see cref="MidiReader"/> should read MIDI data.
        /// If the property is set to <c>null</c>, the default value will be used.
        /// </summary>
        /// <remarks>
        /// <para>These settings specify reading binary data without knowledge of MIDI data structures.</para>
        /// </remarks>
        public ReaderSettings ReaderSettings { get; set; } = new ReaderSettings();

        #endregion
    }
}
