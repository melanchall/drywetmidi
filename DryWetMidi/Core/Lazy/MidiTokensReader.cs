using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// Provides a way to read a MIDI file sequentially token by token keeping
    /// low memory consumption. See
    /// <see href="xref:a_file_lazy_reading_writing">Lazy reading/writing</see> article to learn more.
    /// </summary>
    /// <seealso cref="MidiTokensWriter"/>
    public sealed partial class MidiTokensReader : IDisposable, IAsyncDisposable
    {
        #region Nested classes

        private sealed class Instruction
        {
            public static readonly Instruction Read = new Instruction(InstructionType.Read, null);

            public InstructionType InstructionType { get; }

            public MidiToken? Token { get; }

            public static Instruction ReturnToken(MidiToken? midiToken)
            {
                return new Instruction(InstructionType.ReturnToken, midiToken);
            }

            private Instruction(InstructionType instructionType, MidiToken? midiToken)
            {
                InstructionType = instructionType;
                Token = midiToken;
            }
        }

        #endregion

        #region Enums

        private enum State
        {
            Initial = 0,
            ChunkHeader,
            ChunkContent
        }

        private enum InstructionType
        {
            Read,
            ReturnToken
        }

        #endregion

        #region Constants

        private const int NoOperation = 0;
        private const int OperationInProgress = 1;

        private static readonly Dictionary<State, State> StatesTransitions = new Dictionary<State, State>
        {
            [State.Initial] = State.ChunkHeader,
            [State.ChunkHeader] = State.ChunkContent,
            [State.ChunkContent] = State.ChunkHeader,
        };

        #endregion

        #region Fields

        private readonly Stream _stream;
        private readonly MidiReader _reader;
        private readonly ReadingSettings _settings;
        private readonly bool _disposeStream;

        private State _state = State.Initial;
        private long? _smfEndPosition = null;
        private string? _chunkId = null;
        private uint _chunkSize;

        private long _endReaderPosition;
        private byte? _currentChannelEventStatusByte;

        private bool _disposed;
        private int _operation;

        #endregion

        #region Constructor

        internal MidiTokensReader(Stream stream, ReadingSettings? settings, bool disposeStream)
        {
            _stream = stream;
            if (!_stream.CanRead)
                throw new ArgumentException("Stream doesn't support reading.", nameof(stream));

            _settings = settings ?? new ReadingSettings();

            if (_settings.ReaderSettings == null)
                _settings.ReaderSettings = new ReaderSettings();

            _reader = new MidiReader(_stream, _settings.ReaderSettings);
            _reader.LimitBytesToRead(_settings.MaxBytesToRead);

            _disposeStream = disposeStream;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Reads a next MIDI token from the underlying stream.
        /// </summary>
        /// <returns>An instance of the <see cref="MidiToken"/>.</returns>
        /// <exception cref="IOException">An I/O error occurred while reading the file.</exception>
        /// <exception cref="NoHeaderChunkException">There is no header chunk in a file and that should be treated as error
        /// according to the <see cref="ReadingSettings.NoHeaderChunkPolicy"/> of the used settings.</exception>
        /// <exception cref="InvalidChunkSizeException">Actual header or track chunk's size differs from the one declared
        /// in its header and that should be treated as error according to the <see cref="ReadingSettings.InvalidChunkSizePolicy"/>
        /// of the used settings.</exception>
        /// <exception cref="UnknownChunkException">Chunk to be read has unknown ID and that
        /// should be treated as error according to the <see cref="ReadingSettings.UnknownChunkIdPolicy"/> of the
        /// used settings.</exception>
        /// <exception cref="UnexpectedTrackChunksCountException">Actual track chunks
        /// count differs from the expected one (declared in the file header) and that should be treated as error according to
        /// the <see cref="ReadingSettings.UnexpectedTrackChunksCountPolicy"/> of the used settings.</exception>
        /// <exception cref="UnknownFileFormatException">The header chunk of the file specifies unknown file format and
        /// that should be treated as error according to the <see cref="ReadingSettings.UnknownFileFormatPolicy"/> of
        /// the used settings.</exception>
        /// <exception cref="InvalidChannelEventParameterValueException">Value of a channel event's parameter
        /// just read is invalid (is out of [0; 127] range) and that should be treated as error according to the
        /// <see cref="ReadingSettings.InvalidChannelEventParameterValuePolicy"/> of the used settings.</exception>
        /// <exception cref="InvalidMetaEventParameterValueException">Value of a meta event's parameter
        /// just read is invalid and that should be treated as error according to the
        /// <see cref="ReadingSettings.InvalidMetaEventParameterValuePolicy"/> of the used settings.</exception>
        /// <exception cref="UnknownChannelEventException">Reader has encountered an unknown channel event and that
        /// should be treated as error according to the <see cref="ReadingSettings.UnknownChannelEventPolicy"/> of
        /// the used settings.</exception>
        /// <exception cref="NotEnoughBytesException">MIDI file data cannot be read since the reader's underlying stream doesn't
        /// have enough bytes and that should be treated as error according to the <see cref="ReadingSettings.NotEnoughBytesPolicy"/>
        /// of the used settings.</exception>
        /// <exception cref="UnexpectedRunningStatusException">Unexpected running status is encountered.</exception>
        /// <exception cref="MissedEndOfTrackEventException">Track chunk doesn't end with <c>End Of Track</c> event and that
        /// should be treated as error according to the <see cref="ReadingSettings.MissedEndOfTrackPolicy"/> of
        /// the used settings.</exception>
        /// <exception cref="InvalidOperationException"><see cref="ReaderSettings.Buffer"/> of the used settings
        /// is <c>null</c> in case of <see cref="ReaderSettings.BufferingPolicy"/> set to
        /// <see cref="BufferingPolicy.UseCustomBuffer"/>.</exception>
        /// <exception cref="VlqNumberOverflowException">A variable-length quantity (VLQ) number in the file is too large.</exception>
        /// <exception cref="TooManyBytesToReadException">Count of bytes to read exceeds <see cref="ReadingSettings.MaxBytesToRead"/>.</exception>
        /// <exception cref="EventDataTooLargeException">Size of the data of a system exclusive or meta event exceeds <see cref="ReadingSettings.MaxEventDataSize"/>.</exception>
        /// <exception cref="DeltaTimeTooLargeException">Delta-time of an event exceeds <see cref="ReadingSettings.MaxDeltaTime"/>.</exception>
        public MidiToken? ReadToken()
        {
            EnterOperation();
            try
            {
                return ReadTokenCore();
            }
            finally
            {
                Volatile.Write(ref _operation, NoOperation);
            }
        }

        /// <summary>
        /// Reads the next token using asynchronous stream I/O.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel reading.</param>
        /// <returns>The next token, or <c>null</c> at the end.</returns>
        /// <remarks>
        /// Operations on one reader must not overlap. After a failed or canceled
        /// read the reader should be disposed; partial reading state cannot be rolled back.
        /// </remarks>
        /// <exception cref="IOException">An I/O error occurred while reading the file.</exception>
        /// <exception cref="UnknownFileFormatException">The file header specifies an unknown format
        /// and <see cref="ReadingSettings.UnknownFileFormatPolicy"/> requires an error.</exception>
        /// <exception cref="InvalidChannelEventParameterValueException">A channel event parameter is
        /// outside [0; 127] and <see cref="ReadingSettings.InvalidChannelEventParameterValuePolicy"/>
        /// requires an error.</exception>
        /// <exception cref="InvalidMetaEventParameterValueException">A meta event parameter is invalid
        /// and <see cref="ReadingSettings.InvalidMetaEventParameterValuePolicy"/> requires an error.</exception>
        /// <exception cref="UnknownChannelEventException">An unknown channel event was encountered
        /// and <see cref="ReadingSettings.UnknownChannelEventPolicy"/> requires an error.</exception>
        /// <exception cref="NotEnoughBytesException">The stream has insufficient data
        /// and <see cref="ReadingSettings.NotEnoughBytesPolicy"/> requires an error.</exception>
        /// <exception cref="UnexpectedRunningStatusException">Unexpected running status was encountered.</exception>
        /// <exception cref="VlqNumberOverflowException">A variable-length quantity (VLQ) number
        /// in the file is too large.</exception>
        /// <exception cref="ObjectDisposedException">The reader or its underlying stream is disposed.</exception>
        /// <exception cref="InvalidOperationException">Another operation is in progress, or a required
        /// unknown-channel-event callback is missing.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
        /// <exception cref="MidiFileTooLargeException">An event exceeds the configured memory limit.</exception>
        /// <exception cref="TooManyBytesToReadException">Count of bytes to read exceeds <see cref="ReadingSettings.MaxBytesToRead"/>.</exception>
        /// <exception cref="EventDataTooLargeException">Size of the data of a system exclusive or meta event exceeds <see cref="ReadingSettings.MaxEventDataSize"/>.</exception>
        /// <exception cref="DeltaTimeTooLargeException">Delta-time of an event exceeds <see cref="ReadingSettings.MaxDeltaTime"/>.</exception>
        public async Task<MidiToken?> ReadTokenAsync(CancellationToken cancellationToken = default)
        {
            EnterOperation();
            try
            {
                return await ReadTokenCoreAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _operation, NoOperation);
            }
        }

        #endregion

        #region IDisposable

        /// <summary>
        /// Releases all resources used by the current <see cref="MidiTokensReader"/>.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            EnterOperation();

            try
            {
                Dispose(true);
            }
            finally
            {
                Volatile.Write(ref _operation, NoOperation);
            }
        }

        /// <summary>
        /// Releases the reader and asynchronously disposes an owned stream.
        /// </summary>
        /// <returns>A task representing disposal.</returns>
        /// <exception cref="InvalidOperationException">Another reader operation is in progress.</exception>
        /// <exception cref="IOException">An I/O error occurred while disposing the owned stream.</exception>
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            EnterOperation();

            try
            {
                try
                {
                    _reader.Dispose();

                    if (_disposeStream)
                        await _stream.DisposeAsync().ConfigureAwait(false);
                }
                finally
                {
                    _disposed = true;
                }
            }
            finally
            {
                Volatile.Write(ref _operation, NoOperation);
            }
        }

        #endregion

        #region Methods

        internal void Initialize()
        {
            if (_reader.EndReached)
                throw new ArgumentException("Stream is already read.", "stream");
        }

        private void EnterOperation()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(MidiTokensReader));

            if (Interlocked.CompareExchange(ref _operation, OperationInProgress, NoOperation) != NoOperation)
                throw new InvalidOperationException("Another reader operation is already in progress.");
        }

        private MidiToken? ReadTokenCore()
        {
            Instruction? instruction = null;

            var startPosition = _reader.Position;

            do
            {
                if ((_smfEndPosition != null && _reader.Position >= _smfEndPosition) || _reader.EndReached)
                    return null;

                try
                {
                    switch (_state)
                    {
                        case State.Initial:
                            instruction = ProcessInitialState();
                            break;
                        case State.ChunkHeader:
                            instruction = ProcessChunkHeaderState();
                            break;
                        case State.ChunkContent:
                            instruction = ProcessChunkContentState();
                            break;
                        default:
                            throw new InvalidOperationException($"Unexpected state: {_state}.");
                    }
                }
                catch (NotEnoughBytesException ex)
                {
                    ReactOnNotEnoughBytes(_settings.NotEnoughBytesPolicy, ex);
                    _reader.ThrowIfBytesLimitExceeded();
                    return null;
                }
                catch (EndOfStreamException ex)
                {
                    ReactOnNotEnoughBytes(_settings.NotEnoughBytesPolicy, ex);
                    _reader.ThrowIfBytesLimitExceeded();
                    return null;
                }
            }
            while (instruction?.InstructionType == InstructionType.Read);

            _reader.ThrowIfBytesLimitExceeded();

            var token = instruction?.Token;
            if (token != null)
            {
                token.Position = startPosition;
                token.Length = _reader.Position - startPosition;
            }

            return token;
        }

        private static void ReactOnNotEnoughBytes(NotEnoughBytesPolicy policy, Exception exception)
        {
            if (policy == NotEnoughBytesPolicy.Abort)
                throw new NotEnoughBytesException("MIDI file cannot be read since the reader's underlying stream doesn't have enough bytes.", exception);
        }

        private Instruction ProcessInitialState()
        {
            MidiFileReadingUtilities.ReadRmidPreamble(_reader, out _smfEndPosition);
            GoToNextState();
            return Instruction.Read;
        }

        private Instruction ProcessChunkHeaderState()
        {
            _chunkId = _reader.ReadString(MidiChunk.IdLength);
            if (_chunkId.Length < MidiChunk.IdLength)
            {
                switch (_settings.NotEnoughBytesPolicy)
                {
                    case NotEnoughBytesPolicy.Abort:
                        throw new NotEnoughBytesException(
                            "Chunk ID cannot be read since the reader's underlying stream doesn't have enough bytes.",
                            MidiChunk.IdLength,
                            _chunkId.Length);
                    case NotEnoughBytesPolicy.Ignore:
                        return Instruction.ReturnToken(null);
                }
            }

            //

            _chunkSize = MidiChunk.ReadSize(_reader, out var readerPosition);
            _endReaderPosition = _reader.Position + _chunkSize;
            _currentChannelEventStatusByte = null;

            GoToNextState();
            return Instruction.ReturnToken(new ChunkHeaderToken(_chunkId, _chunkSize));
        }

        private Instruction ProcessChunkContentState()
        {
            switch (_chunkId)
            {
                case HeaderChunk.Id:
                    {
                        HeaderChunk.ReadData(_reader, _settings, out var fileFormat, out var timeDivision, out var tracksNumber);

                        GoToNextState();
                        return Instruction.ReturnToken(new FileHeaderToken(fileFormat, timeDivision, tracksNumber));
                    }
                case TrackChunk.Id:
                    {
                        if (CanReadChunkData())
                        {
                            var midiEvent = TrackChunk.ReadEvent(_reader, _settings, ref _currentChannelEventStatusByte);
                            if (midiEvent != null)
                                return Instruction.ReturnToken(new MidiEventToken(midiEvent));
                            return Instruction.Read;
                        }
                    }
                    break;
                default:
                    {
                        if (CanReadChunkData())
                        {
                            var packetSize = _settings.ReaderSettings.BytesPacketMaxLength;
                            var remainingBytesCount = _endReaderPosition - _reader.Position;
                            var dataSize = (int)Math.Min(remainingBytesCount, packetSize);
                            _reader.ThrowIfBytesLimitExceeded(dataSize);

                            var data = _reader.ReadBytes(dataSize);
                            return Instruction.ReturnToken(new BytesPacketToken(data));
                        }
                    }
                    break;
            }

            GoToNextState();
            return Instruction.Read;
        }

        private bool CanReadChunkData()
        {
            return _reader.Position < _endReaderPosition && !_reader.EndReached;
        }

        private void GoToNextState()
        {
            _state = StatesTransitions[_state];
        }

        private void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                _reader.Dispose();
                if (_disposeStream)
                    _stream.Dispose();
            }

            _disposed = true;
        }

        #endregion
    }
}
