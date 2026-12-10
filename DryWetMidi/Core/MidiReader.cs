using Melanchall.DryWetMidi.Common;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;

namespace Melanchall.DryWetMidi.Core
{
    /// <summary>
    /// Reader of the MIDI data types.
    /// </summary>
    /// <remarks>
    /// Asynchronous methods leave the underlying stream open and must not overlap other operations
    /// on this reader. Their optional cancellation tokens default to no cancellation.
    /// Buffers are filled on the first read, using synchronous or asynchronous I/O according
    /// to the operation requested.
    /// </remarks>
    public sealed partial class MidiReader : IDisposable
    {
        #region Constants

        private static readonly byte[] EmptyByteArray = new byte[0];

        private const int VlqIntMaxBytes = 5;
        private const long VlqIntLastCheckReference = int.MaxValue >> 7;

        private const int VlqLongMaxBytes = 9;
        private const long VlqLongLastCheckReference = long.MaxValue >> 7;

        #endregion

        #region Fields

        private readonly ReaderSettings _settings;

        private readonly Stream _stream;
        private readonly bool _isStreamWrapped;

        private readonly bool _useBuffering;
        private byte[]? _buffer;
        private int _bufferSize;
        private int _bufferPosition;
        private long _bufferStart = -1;

        private long _position;
        private readonly long _positionBase;

        private long? _maxBytesToRead;
        private long _bytesToReadStartPosition;
        private bool _isBufferLimitedByMaxBytesToRead;

        private bool _disposed;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="MidiReader"/> with the specified stream.
        /// </summary>
        /// <param name="stream">Stream to read MIDI file from.</param>
        /// <param name="settings">Settings according to which MIDI data should be read.</param>
        /// <exception cref="ArgumentNullException">
        /// <para>One of the following errors occurred:</para>
        /// <list type="bullet">
        /// <item>
        /// <description><paramref name="stream"/> is <c>null</c>.</description>
        /// </item>
        /// <item>
        /// <description><paramref name="settings"/> is <c>null</c>.</description>
        /// </item>
        /// </list>
        /// </exception>
        /// <exception cref="InvalidOperationException"><see cref="ReaderSettings.Buffer"/> of <paramref name="settings"/>
        /// is <c>null</c> in case of <see cref="ReaderSettings.BufferingPolicy"/> set to
        /// <see cref="BufferingPolicy.UseCustomBuffer"/>.</exception>
        public MidiReader(Stream stream, ReaderSettings settings)
        {
            ThrowIfArgument.IsNull(nameof(stream), stream);
            ThrowIfArgument.IsNull(nameof(settings), settings);

            _settings = settings;

            if (!stream.CanSeek)
            {
                stream = new StreamWrapper(stream, settings.NonSeekableStreamBufferSize);
                _isStreamWrapped = true;
            }

            _stream = stream;
            Length = _stream.Length;

            _useBuffering = _settings.BufferingPolicy != BufferingPolicy.DontUseBuffering && !_isStreamWrapped && !(_stream is MemoryStream);
            if (_useBuffering && settings.BufferingPolicy != BufferingPolicy.BufferAllData)
                PrepareBuffer();
        }

        internal MidiReader(byte[] bytes, int offset, int length, ReaderSettings settings, long positionBase = 0)
        {
            ThrowIfArgument.IsNull(nameof(bytes), bytes);
            ThrowIfArgument.IsEmptyCollection(nameof(bytes), bytes, "Bytes is empty array.");
            ThrowIfArgument.IsOutOfRange(nameof(offset), offset, 0, bytes.Length - 1, "Offset is out of range.");
            ThrowIfArgument.IsOutOfRange(nameof(length), length, 0, bytes.Length - offset, "Length is out of range.");
            ThrowIfArgument.IsNull(nameof(settings), settings);

            _settings = settings;
            _positionBase = positionBase;

            _stream = default!;

            _useBuffering = true;
            _buffer = bytes;
            _bufferStart = offset;
            _bufferSize = offset + length;
            _position = offset;
            _bufferPosition = offset;

            Length = positionBase + offset + length;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the position within the underlying stream.
        /// </summary>
        /// <remarks>
        /// On non-seekable streams, forward movement consumes bytes and stops at EOF if necessary.
        /// Backward movement is limited to retained replay history. EOF detection does not change
        /// the position. An I/O failure can leave forward movement partially completed.
        /// </remarks>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        /// <exception cref="ObjectDisposedException">Property was called after the reader was disposed.</exception>
        /// <exception cref="InvalidOperationException">A backward position is outside the non-seekable stream's replay buffer.</exception>
        public long Position
        {
            get { return _useBuffering ? _positionBase + _position : _stream.Position; }
            set
            {
                if (_useBuffering)
                    _bufferPosition += (int)(value - _positionBase - _position);
                else
                    _stream.Position = value;

                _position = value - _positionBase;
            }
        }

        /// <summary>
        /// Gets length of the underlying stream.
        /// </summary>
        /// <remarks>
        /// Returns <see cref="long.MaxValue"/> when the underlying stream is non-seekable.
        /// This value represents an unknown length, not the number of available bytes.
        /// Use <see cref="EndReached"/> to detect the end of the stream.
        /// </remarks>
        public long Length { get; }

        internal long? KnownLength => _isStreamWrapped ? ((StreamWrapper)_stream).KnownLength : Length;

        internal long? RemainingBytes => KnownLength is long length ? Math.Max(0, length - Position) : (long?)null;

        internal long EstimatedMemorySize { get; private set; }

        internal void AddEstimatedMemory(long bytes, ReadingSettings settings)
        {
            EstimatedMemorySize += bytes;
            ThrowIfMemoryLimitExceeded(0, settings);
        }

        internal void ThrowIfMemoryLimitExceeded(long additionalBytes, ReadingSettings settings)
        {
            var estimatedSize = EstimatedMemorySize + additionalBytes;
            if (settings.MaxMemorySize != null && estimatedSize > settings.MaxMemorySize.Value)
                throw new MidiFileTooLargeException(estimatedSize, settings.MaxMemorySize.Value);
        }

        internal int ReadEventsCount { get; private set; }

        internal void AddReadEvent(ReadingSettings settings)
        {
            if (settings.MaxEventsCount != null && ReadEventsCount >= settings.MaxEventsCount.Value)
                throw new TooManyEventsException(settings.MaxEventsCount.Value);

            ReadEventsCount++;
        }

        internal void LimitBytesToRead(long? maxBytesToRead)
        {
            if (maxBytesToRead == null)
                return;

            _maxBytesToRead = maxBytesToRead.Value;
            _bytesToReadStartPosition = Position;
        }

        /// <summary>
        /// Throws <see cref="TooManyBytesToReadException"/> if the current position, moved forward
        /// by <paramref name="additionalBytes"/> (both limited by the known end of the stream), goes beyond
        /// the limit set by <see cref="LimitBytesToRead(long?)"/>.
        /// </summary>
        internal void ThrowIfBytesLimitExceeded(long additionalBytes = 0)
        {
            if (_maxBytesToRead == null)
                return;

            var position = Position;
            var knownLength = KnownLength;
            if (knownLength != null && position > knownLength.Value)
                position = knownLength.Value;

            var remainingBytes = RemainingBytes;
            if (remainingBytes != null && additionalBytes > remainingBytes.Value)
                additionalBytes = remainingBytes.Value;

            var bytesCount = position - _bytesToReadStartPosition + Math.Max(additionalBytes, 0);
            if (bytesCount > _maxBytesToRead.Value)
                throw new TooManyBytesToReadException(bytesCount, _maxBytesToRead.Value);
        }

        /// <summary>
        /// Gets a value indicating whether end of the underlying stream is reached.
        /// </summary>
        /// <remarks>
        /// On a non-seekable stream this check can read one look-ahead byte without advancing
        /// <see cref="Position"/>. Repeated checks reuse the byte or cached EOF. Retained replay
        /// bytes remain readable after physical EOF.
        /// </remarks>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        /// <exception cref="ObjectDisposedException">Property was called after the reader was disposed.</exception>
        public bool EndReached => Position >= Length || (_isStreamWrapped && ((StreamWrapper)_stream).IsEndReached());

        #endregion

        #region Methods

        /// <summary>
        /// Reads a byte from the underlying stream and advances the current position by one byte.
        /// </summary>
        /// <returns>The next byte read from the underlying stream.</returns>
        /// <exception cref="EndOfStreamException">The end of the underlying stream is reached.</exception>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        public byte ReadByte()
        {
            if (_useBuffering)
            {
                if (!EnsureBufferIsReadyForReading())
                    throw new EndOfStreamException();

                var result = _buffer[_bufferPosition];
                Position++;
                return result;
            }
            else
            {
                var result = _stream.ReadByte();
                if (result < 0)
                    throw new EndOfStreamException();

                return (byte)result;
            }
        }

        /// <summary>
        /// Reads a signed byte from the underlying stream and advances the current position by one byte.
        /// </summary>
        /// <returns>A signed byte read from the underlying stream.</returns>
        /// <exception cref="EndOfStreamException">The end of the underlying stream is reached.</exception>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        public sbyte ReadSByte()
        {
            return (sbyte)ReadByte();
        }

        /// <summary>
        /// Reads the specified number of bytes from the underlying stream into a byte array
        /// and advances the current position by that number of bytes.
        /// </summary>
        /// <param name="count">The number of bytes to read. This value must be 0 or a
        /// non-negative number or an exception will occur.</param>
        /// <returns>A byte array containing data read from the underlying stream. This might be less
        /// than the number of bytes requested if the end of the stream is reached.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        public byte[] ReadBytes(int count)
        {
            ThrowIfArgument.IsNegative(nameof(count), count, "Count is negative.");

            if (!_isStreamWrapped && count > 0)
            {
                // Declared size can be far greater than the actual data (malformed or malicious file),
                // so don't allocate more than the stream can provide
                var available = Length - Position;
                if (available < count)
                    count = (int)Math.Max(available, 0);
            }

            if (_isStreamWrapped && count > _settings.NonSeekableStreamIncrementalBytesReadingThreshold)
            {
                var bytesList = new List<byte[]>();
                var totalCount = 0;

                while (count > 0)
                {
                    var bytes = ReadBytesInternal(Math.Min(count, _settings.NonSeekableStreamIncrementalBytesReadingStep));
                    if (bytes.Length == 0)
                        break;

                    count -= bytes.Length;
                    totalCount += bytes.Length;
                    bytesList.Add(bytes);
                }

                return CombineBytes(bytesList, totalCount);
            }

            return ReadBytesInternal(count);
        }

        /// <summary>
        /// Reads a WORD value (16-bit unsigned integer) from the underlying stream and
        /// advances the current position by two bytes.
        /// </summary>
        /// <returns>A 16-bit unsigned integer read from the underlying stream.</returns>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        /// <exception cref="NotEnoughBytesException">Not enough bytes in the stream to read a WORD.</exception>
        public ushort ReadWord()
        {
            const int wordSize = sizeof(ushort);

            Span<byte> bytes = stackalloc byte[wordSize];
            var bytesRead = ReadBytesInternal(bytes);
            if (bytesRead < wordSize)
                throw new NotEnoughBytesException("Not enough bytes in the stream to read a WORD.", wordSize, bytesRead);

            return BinaryPrimitives.ReadUInt16BigEndian(bytes);
        }

        /// <summary>
        /// Reads a DWORD value (32-bit unsigned integer) from the underlying stream and
        /// advances the current position by four bytes.
        /// </summary>
        /// <returns>A 32-bit unsigned integer read from the underlying stream.</returns>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        /// <exception cref="NotEnoughBytesException">Not enough bytes in the stream to read a DWORD.</exception>
        public uint ReadDword()
        {
            const int dwordSize = sizeof(uint);

            Span<byte> bytes = stackalloc byte[dwordSize];
            var bytesRead = ReadBytesInternal(bytes);
            if (bytesRead < dwordSize)
                throw new NotEnoughBytesException("Not enough bytes in the stream to read a DWORD.", dwordSize, bytesRead);

            return BinaryPrimitives.ReadUInt32BigEndian(bytes);
        }

        /// <summary>
        /// Reads an INT16 value (16-bit signed integer) from the underlying stream and
        /// advances the current position by two bytes.
        /// </summary>
        /// <returns>A 16-bit signed integer read from the underlying stream.</returns>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        /// <exception cref="NotEnoughBytesException">Not enough bytes in the stream to read an INT16.</exception>
        public short ReadInt16()
        {
            const int int16Size = sizeof(short);

            Span<byte> bytes = stackalloc byte[int16Size];
            var bytesRead = ReadBytesInternal(bytes);
            if (bytesRead < int16Size)
                throw new NotEnoughBytesException("Not enough bytes in the stream to read a INT16.", int16Size, bytesRead);

            return BinaryPrimitives.ReadInt16BigEndian(bytes);
        }

        /// <summary>
        /// Reads the specified number of characters from the underlying stream, returns the
        /// data as string, and advances the current position by that number of characters.
        /// </summary>
        /// <param name="count">The length of string to read.</param>
        /// <returns>The string being read.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        public string ReadString(int count)
        {
            var bytes = ReadBytes(count);
            return SmfConstants.DefaultTextEncoding.GetString(bytes);
        }

        /// <summary>
        /// Reads a 32-bit signed integer presented in compressed format called variable-length quantity (VLQ)
        /// from the underlying stream.
        /// </summary>
        /// <remarks>
        /// Numbers in VLQ format are represented 7 bits per byte, most significant bits first.
        /// All bytes except the last have bit 7 set, and the last byte has bit 7 clear. If the
        /// number is between 0 and 127, it is thus represented exactly as one byte.
        /// </remarks>
        /// <returns>A 32-bit signed integer read from the underlying stream.</returns>
        /// <exception cref="NotEnoughBytesException">Not enough bytes in the stream to read a variable-length quantity
        /// number.</exception>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        public int ReadVlqNumber() =>
            (int)ReadVlqNumberCore(VlqIntMaxBytes, VlqIntLastCheckReference);

        /// <summary>
        /// Reads a 64-bit signed integer presented in compressed format called variable-length quantity (VLQ)
        /// from the underlying stream.
        /// </summary>
        /// <remarks>
        /// Numbers in VLQ format are represented 7 bits per byte, most significant bits first.
        /// All bytes except the last have bit 7 set, and the last byte has bit 7 clear. If the
        /// number is between 0 and 127, it is thus represented exactly as one byte.
        /// </remarks>
        /// <returns>A 64-bit signed integer read from the underlying stream.</returns>
        /// <exception cref="NotEnoughBytesException">Not enough bytes in the stream to read a variable-length quantity
        /// number.</exception>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        public long ReadVlqLongNumber() =>
            ReadVlqNumberCore(VlqLongMaxBytes, VlqLongLastCheckReference);

        /// <summary>
        /// Reads a DWORD value (32-bit unsigned integer) presented by 3 bytes from the underlying
        /// stream and advances the current position by three bytes.
        /// </summary>
        /// <returns>A 32-bit unsigned integer read from the underlying stream.</returns>
        /// <exception cref="ObjectDisposedException">Method was called after the reader was disposed.</exception>
        /// <exception cref="IOException">An I/O error occurred on the underlying stream.</exception>
        /// <exception cref="NotEnoughBytesException">Not enough bytes in the stream to read a 3-byte DWORD.</exception>
        public uint Read3ByteDword()
        {
            const int dwordSize = 3;

            Span<byte> bytes = stackalloc byte[dwordSize];
            var bytesRead = ReadBytesInternal(bytes);
            if (bytesRead < dwordSize)
                throw new NotEnoughBytesException("Not enough bytes in the stream to read a 3-byte DWORD.", dwordSize, bytesRead);

            return (uint)((bytes[0] << 16) + (bytes[1] << 8) + bytes[2]);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private long ReadVlqNumberCore(int maxBytes, long lastCheckReference)
        {
            long result = 0;
            int bytesRead = 0;

            try
            {
                byte b;

                do
                {
                    if (++bytesRead > maxBytes)
                        throw new VlqNumberOverflowException("VLQ number is too large.");

                    b = ReadByte();

                    if (bytesRead == maxBytes && ((b >> 7) != 0 || result > lastCheckReference))
                        throw new VlqNumberOverflowException("VLQ number is too large.");

                    result = (result << 7) + (b & 127);
                }
                while (b >> 7 != 0);
            }
            catch (EndOfStreamException ex)
            {
                throw new NotEnoughBytesException("Not enough bytes in the stream to read a variable-length quantity number.", ex);
            }

            return result;
        }

        private byte[] ReadBytesInternal(int count)
        {
            if (count == 0)
                return EmptyByteArray;

            var result = new byte[count];
            var bytesRead = ReadBytesInternal(result);

            if (bytesRead == result.Length)
                return result;

            var copy = new byte[bytesRead];
            result.AsSpan(0, bytesRead).CopyTo(copy);
            return copy;
        }

        private static byte[] CombineBytes(List<byte[]> packets, int count)
        {
            var result = new byte[count];
            var offset = 0;

            foreach (var packet in packets)
            {
                Buffer.BlockCopy(packet, 0, result, offset, packet.Length);
                offset += packet.Length;
            }

            return result;
        }

        private int ReadBytesInternal(Span<byte> destination)
        {
            if (destination.IsEmpty)
                return 0;

            return _useBuffering
                ? ReadBytesWithBuffering(destination)
                : ReadBytesWithoutBuffering(destination);
        }

        private int ReadBytesWithBuffering(Span<byte> destination)
        {
            var bytesRead = 0;

            while (!destination.IsEmpty && EnsureBufferIsReadyForReading())
            {
                var bytesToRead = Math.Min(_bufferSize - _bufferPosition, destination.Length);
                _buffer!.AsSpan(_bufferPosition, bytesToRead).CopyTo(destination);
                Position += bytesToRead;

                destination = destination.Slice(bytesToRead);
                bytesRead += bytesToRead;
            }

            return bytesRead;
        }

        private int ReadBytesWithoutBuffering(Span<byte> destination)
        {
            var bytesRead = 0;

            do
            {
                var readBytesCount = _stream.Read(destination);
                if (readBytesCount == 0)
                    break;

                bytesRead += readBytesCount;
                destination = destination.Slice(readBytesCount);
            }
            while (!destination.IsEmpty);

            return bytesRead;
        }

        [MemberNotNullWhen(true, nameof(_buffer))]
        private bool EnsureBufferIsReadyForReading()
        {
            if (_buffer == null)
                PrepareBuffer();

            if (EndReached)
                return false;

            if (_position < _bufferStart || _position >= _bufferStart + _bufferSize)
            {
                ThrowIfBytesLimitExceededByBuffer();

                _stream.Position = (_position / _buffer!.Length) * _buffer.Length;
                _bufferStart = _stream.Position;

                var totalReadBytesCount = 0;
                var count = _buffer.Length;

                do
                {
                    var readBytesCount = _stream.Read(_buffer.AsSpan(totalReadBytesCount, count));
                    if (readBytesCount == 0)
                        break;

                    totalReadBytesCount += readBytesCount;
                    count -= readBytesCount;
                }
                while (count > 0);

                if (totalReadBytesCount == 0)
                    return false;

                _bufferPosition = (int)(_position % _buffer.Length);
                _bufferSize = totalReadBytesCount;
                return true;
            }

            return _bufferSize > 0;
        }

        private void PrepareBuffer()
        {
            if (!_useBuffering)
                return;

            switch (_settings.BufferingPolicy)
            {
                case BufferingPolicy.BufferAllData:
                    {
                        var limitedBufferSize = GetBufferSizeLimitedByMaxBytesToRead();
                        if (limitedBufferSize != null)
                        {
                            _buffer = new byte[limitedBufferSize.Value];
                            _bufferSize = ReadBytesWithoutBuffering(_buffer);
                            _isBufferLimitedByMaxBytesToRead = true;
                        }
                        else
                        {
                            using (var dataStream = new MemoryStream())
                            {
                                _stream.CopyTo(dataStream);
                                _buffer = dataStream.ToArray();
                            }

                            _bufferSize = _buffer.Length;
                        }

                        _bufferStart = 0;
                    }
                    break;

                case BufferingPolicy.UseFixedSizeBuffer:
                    {
                        _buffer = new byte[_settings.BufferSize];
                    }
                    break;

                case BufferingPolicy.UseCustomBuffer:
                    {
                        if (_settings.Buffer == null)
                            throw new InvalidOperationException($"Buffer is null for {_settings.BufferingPolicy} buffering policy.");

                        _buffer = _settings.Buffer;
                    }
                    break;
            }
        }

        private int? GetBufferSizeLimitedByMaxBytesToRead()
        {
            if (_maxBytesToRead == null)
                return null;

            // Data beyond the limit can't be read without exceeding it, so there is no need to buffer it
            var maxBufferSize = _bytesToReadStartPosition + _maxBytesToRead.Value;
            var remainingBytesCount = Length - _stream.Position;
            if (maxBufferSize >= remainingBytesCount || maxBufferSize > int.MaxValue)
                return null;

            return (int)Math.Max(maxBufferSize, 0);
        }

        private void ThrowIfBytesLimitExceededByBuffer()
        {
            if (_isBufferLimitedByMaxBytesToRead)
                throw new TooManyBytesToReadException(Position - _bytesToReadStartPosition + 1, _maxBytesToRead!.Value);
        }

        #endregion

        #region IDisposable

        /// <summary>
        /// Releases all resources used by the current instance of the <see cref="MidiReader"/> class.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
        }

        private void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
            }

            _disposed = true;
        }

        #endregion
    }
}