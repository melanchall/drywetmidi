using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Tests.Utilities;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace Melanchall.DryWetMidi.Tests.Core
{
    public sealed partial class MidiFileTests
    {
        #region Nested classes

        public enum TruncatedDataType
        {
            ChunkId,
            ChunkSize,
            Event
        }

        private sealed class EndlessStream : Stream
        {
            private readonly byte[] _prefix;
            private readonly byte[] _pattern;

            public EndlessStream(byte[] prefix, byte[] pattern)
            {
                _prefix = prefix;
                _pattern = pattern;
            }

            public long BytesRead { get; private set; }

            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => false;

            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get { throw new NotSupportedException(); }
                set { throw new NotSupportedException(); }
            }

            public override void Flush()
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                for (var i = 0; i < count; i++)
                {
                    buffer[offset + i] = GetByte(BytesRead++);
                }

                return count;
            }

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            private byte GetByte(long position)
            {
                return position < _prefix.Length
                    ? _prefix[position]
                    : _pattern[(position - _prefix.Length) % _pattern.Length];
            }
        }

        private sealed class ReadBytesCountingStream : Stream
        {
            private readonly MemoryStream _memoryStream;

            public ReadBytesCountingStream(byte[] bytes)
            {
                _memoryStream = new MemoryStream(bytes, false);
            }

            public long BytesRead { get; private set; }

            public override bool CanRead => true;

            public override bool CanSeek => true;

            public override bool CanWrite => false;

            public override long Length => _memoryStream.Length;

            public override long Position
            {
                get { return _memoryStream.Position; }
                set { _memoryStream.Position = value; }
            }

            public override void Flush()
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                var readBytesCount = _memoryStream.Read(buffer, offset, count);
                BytesRead += readBytesCount;
                return readBytesCount;
            }

            public override long Seek(long offset, SeekOrigin origin) => _memoryStream.Seek(offset, origin);

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    _memoryStream.Dispose();

                base.Dispose(disposing);
            }
        }

        #endregion

        #region Constants

        private const int EndlessStreamMaxBytesRead = 1024 * 1024;

        private static readonly byte[] TrackChunkIdBytes = { 0x4D, 0x54, 0x72, 0x6B };
        private static readonly byte[] UnknownChunkIdBytes = { 0x58, 0x58, 0x58, 0x58 };
        private static readonly byte[] HugeChunkSizeBytes = { 0xFF, 0xFF, 0xFF, 0xFF };

        // Delta-time 0, Note On on channel 0 and running status Note On events after it
        private static readonly byte[] FirstNoteOnEventBytes = { 0x00, 0x90, 0x3C, 0x40 };
        private static readonly byte[] RunningStatusNoteOnEventBytes = { 0x00, 0x3C, 0x40 };

        #endregion

        #region Test methods

        [Test]
        public void ReadingSettings_ReadingLimits_NegativeValue()
        {
            var settings = new ReadingSettings();

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.MaxEventsCountPerTrackChunk = -1, "Negative max events count per track chunk is accepted.");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.MaxEventsCount = -1, "Negative max events count is accepted.");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.MaxChunksCount = -1, "Negative max chunks count is accepted.");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.MaxBytesToRead = -1, "Negative max bytes to read is accepted.");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.MaxEventDataSize = -1, "Negative max event data size is accepted.");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.MaxDeltaTime = -1, "Negative max delta-time is accepted.");
        }

        [Test]
        public void Read_ReadingLimits_DefaultValues()
        {
            var settings = new ReadingSettings();

            ClassicAssert.IsNull(settings.MaxEventsCountPerTrackChunk, "Max events count per track chunk is limited by default.");
            ClassicAssert.IsNull(settings.MaxEventsCount, "Max events count is limited by default.");
            ClassicAssert.IsNull(settings.MaxChunksCount, "Max chunks count is limited by default.");
            ClassicAssert.IsNull(settings.MaxBytesToRead, "Max bytes to read is limited by default.");
            ClassicAssert.IsNull(settings.MaxEventDataSize, "Max event data size is limited by default.");
            ClassicAssert.IsNull(settings.MaxDeltaTime, "Max delta-time is limited by default.");
        }

        [Test]
        public void Read_MaxEventsCountPerTrackChunk_Exceeded()
        {
            var bytes = GetFileBytes(
                new TrackChunk(CreateNotes(1)),
                new TrackChunk(CreateNotes(2)));

            var exception = AssertReadingLimitExceeded<TooManyEventsInTrackChunkException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings { MaxEventsCountPerTrackChunk = 3 });

            ClassicAssert.AreEqual(3, exception.MaxCount, "Max count is invalid.");
        }

        [Test]
        public void Read_MaxEventsCountPerTrackChunk_NotExceeded([Values(4, 5)] int maxEventsCountPerTrackChunk)
        {
            var bytes = GetFileBytes(
                new TrackChunk(CreateNotes(2)),
                new TrackChunk(CreateNotes(2)));

            var file = ReadWithReadingLimits(bytes, () => new ReadingSettings { MaxEventsCountPerTrackChunk = maxEventsCountPerTrackChunk });

            CollectionAssert.AreEqual(new[] { 4, 4 }, file.GetTrackChunks().Select(c => c.Events.Count), "Events counts are invalid.");
        }

        [Test]
        public void Read_MaxEventsCountPerTrackChunk_StoredEndOfTrackIsCounted()
        {
            var bytes = GetFileBytes(new TrackChunk(CreateNotes(1)));

            AssertReadingLimitExceeded<TooManyEventsInTrackChunkException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings { MaxEventsCountPerTrackChunk = 2, EndOfTrackStoringPolicy = EndOfTrackStoringPolicy.Store });

            var file = ReadWithReadingLimits(bytes, () => new ReadingSettings { MaxEventsCountPerTrackChunk = 2 });
            ClassicAssert.AreEqual(2, file.GetTrackChunks().Single().Events.Count, "Events count is invalid.");
        }

        [Test]
        public void Read_MaxEventsCountPerTrackChunk_EndlessTrackChunk()
        {
            var stream = CreateEndlessNotesStream();

            var exception = AssertReadingLimitExceeded<TooManyEventsInTrackChunkException>(
                () => stream = CreateEndlessNotesStream(),
                () => new ReadingSettings { MaxEventsCountPerTrackChunk = 1000 });

            ClassicAssert.AreEqual(1000, exception.MaxCount, "Max count is invalid.");
            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxEventsCount_Exceeded()
        {
            var bytes = GetFileBytes(
                new TrackChunk(CreateNotes(2)),
                new TrackChunk(CreateNotes(1)));

            var exception = AssertReadingLimitExceeded<TooManyEventsException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings { MaxEventsCount = 5, MaxEventsCountPerTrackChunk = 4 });

            ClassicAssert.AreEqual(5, exception.MaxCount, "Max count is invalid.");
        }

        [Test]
        public void Read_MaxEventsCount_NotExceeded([Values(6, 7)] int maxEventsCount)
        {
            var bytes = GetFileBytes(
                new TrackChunk(CreateNotes(2)),
                new TrackChunk(CreateNotes(1)));

            var file = ReadWithReadingLimits(bytes, () => new ReadingSettings { MaxEventsCount = maxEventsCount });

            ClassicAssert.AreEqual(6, file.GetEvents().Count(), "Events count is invalid.");
        }

        [Test]
        public void Read_MaxEventsCount_EndlessTrackChunk()
        {
            var stream = CreateEndlessNotesStream();

            AssertReadingLimitExceeded<TooManyEventsException>(
                () => stream = CreateEndlessNotesStream(),
                () => new ReadingSettings { MaxEventsCount = 1000 });

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxChunksCount_Exceeded()
        {
            var bytes = GetFileBytes(
                new TrackChunk(),
                new TrackChunk(),
                new TrackChunk());

            var exception = AssertReadingLimitExceeded<TooManyChunksException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings { MaxChunksCount = 2 });

            ClassicAssert.AreEqual(2, exception.MaxCount, "Max count is invalid.");
        }

        [Test]
        public void Read_MaxChunksCount_NotExceeded([Values(3, 4)] int maxChunksCount)
        {
            var bytes = GetFileBytes(
                new TrackChunk(),
                new TrackChunk(),
                new TrackChunk());

            var file = ReadWithReadingLimits(bytes, () => new ReadingSettings { MaxChunksCount = maxChunksCount });

            ClassicAssert.AreEqual(3, file.Chunks.Count, "Chunks count is invalid.");
        }

        [Test]
        public void Read_MaxChunksCount_UnknownChunks([Values] UnknownChunkIdPolicy unknownChunkIdPolicy)
        {
            var bytes = GetFileBytes(
                new TrackChunk(),
                new UnknownChunk("Abcd"));
            Func<ReadingSettings> createSettings = () => new ReadingSettings
            {
                MaxChunksCount = 1,
                UnknownChunkIdPolicy = unknownChunkIdPolicy
            };

            switch (unknownChunkIdPolicy)
            {
                case UnknownChunkIdPolicy.Skip:
                    var file = ReadWithReadingLimits(bytes, createSettings);
                    ClassicAssert.AreEqual(1, file.Chunks.Count, "Chunks count is invalid.");
                    break;
                case UnknownChunkIdPolicy.ReadAsUnknownChunk:
                    AssertReadingLimitExceeded<TooManyChunksException>(() => new MemoryStream(bytes), createSettings);
                    break;
                case UnknownChunkIdPolicy.Abort:
                    AssertReadingLimitExceeded<UnknownChunkException>(() => new MemoryStream(bytes), createSettings);
                    break;
            }
        }

        [Test]
        public void Read_MaxChunksCount_ExtraTrackChunkSkipped()
        {
            var bytes = GetFileBytesWithTracksNumber(1, new TrackChunk(), new TrackChunk());

            var file = ReadWithReadingLimits(bytes, () => new ReadingSettings
            {
                MaxChunksCount = 1,
                ExtraTrackChunkPolicy = ExtraTrackChunkPolicy.Skip,
                UnexpectedTrackChunksCountPolicy = UnexpectedTrackChunksCountPolicy.Ignore
            });

            ClassicAssert.AreEqual(1, file.Chunks.Count, "Chunks count is invalid.");
        }

        [Test]
        public void Read_MaxChunksCount_ChunkSizeIsNotRead()
        {
            var bytes = GetHeaderChunkBytes(1)
                .Concat(TrackChunkIdBytes)
                .ToArray();

            AssertReadingLimitExceeded<TooManyChunksException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings
                {
                    MaxChunksCount = 0,
                    NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore
                });
        }

        [Test]
        public void Read_MaxChunksCount_ExtraTrackChunkSizeIsNotRead()
        {
            var bytes = GetHeaderChunkBytes(0)
                .Concat(TrackChunkIdBytes)
                .ToArray();

            AssertReadingLimitExceeded<TooManyChunksException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings
                {
                    MaxChunksCount = 0,
                    NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore,
                    ExtraTrackChunkPolicy = ExtraTrackChunkPolicy.Skip,
                    UnexpectedTrackChunksCountPolicy = UnexpectedTrackChunksCountPolicy.Ignore
                });
        }

        [Test]
        public void Read_MaxChunksCount_ChunkContentIsNotRead()
        {
            var bytes = GetHeaderChunkBytes(0)
                .Concat(UnknownChunkIdBytes)
                .Concat(HugeChunkSizeBytes)
                .ToArray();

            AssertReadingLimitExceeded<TooManyChunksException>(
                () => new NonSeekableMemoryStream(bytes),
                () => new ReadingSettings { MaxChunksCount = 0 });
        }

        [Test]
        public void Read_MaxChunksCount_EndlessChunks()
        {
            var stream = CreateEndlessStream(GetHeaderChunkBytes(0), TrackChunkIdBytes.Concat(new byte[4]).ToArray());

            AssertReadingLimitExceeded<TooManyChunksException>(
                () => stream = CreateEndlessStream(GetHeaderChunkBytes(0), TrackChunkIdBytes.Concat(new byte[4]).ToArray()),
                () => new ReadingSettings { MaxChunksCount = 1000 });

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_Exceeded([Values] bool nonSeekable)
        {
            var bytes = GetFileBytes(new TrackChunk(CreateNotes(10)));
            var maxBytesToRead = bytes.Length - 1;

            var exception = AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => CreateStream(bytes, nonSeekable),
                () => new ReadingSettings { MaxBytesToRead = maxBytesToRead });

            ClassicAssert.AreEqual(maxBytesToRead, exception.MaxBytesCount, "Max bytes count is invalid.");
            ClassicAssert.Greater(exception.BytesCount, maxBytesToRead, "Bytes count is invalid.");
        }

        [Test]
        public void Read_MaxBytesToRead_NotExceeded([Values] bool nonSeekable, [Values(0, 1)] int extraBytesCount)
        {
            var bytes = GetFileBytes(new TrackChunk(CreateNotes(10)));

            var file = ReadWithReadingLimits(
                bytes,
                () => new ReadingSettings { MaxBytesToRead = bytes.Length + extraBytesCount },
                nonSeekable);

            ClassicAssert.AreEqual(20, file.GetEvents().Count(), "Events count is invalid.");
        }

        [Test]
        public void Read_MaxBytesToRead_BufferAllData_Exceeded()
        {
            var bytes = GetLargeNotesFileBytes();
            var stream = new ReadBytesCountingStream(bytes);

            var exception = AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = new ReadBytesCountingStream(bytes),
                () => CreateBufferAllDataSettings(10000));

            ClassicAssert.AreEqual(10000, exception.MaxBytesCount, "Max bytes count is invalid.");
            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_BufferAllData_NotExceeded([Values(0, 1)] int extraBytesCount)
        {
            var bytes = GetFileBytes(new TrackChunk(CreateNotes(10)));

            MidiFile file;
            using (var stream = new ReadBytesCountingStream(bytes))
            {
                file = MidiFile.Read(stream, CreateBufferAllDataSettings(bytes.Length + extraBytesCount));
            }

            using (var stream = new ReadBytesCountingStream(bytes))
            {
                var asynchronousFile = MidiFile.ReadAsync(
                    stream,
                    CreateBufferAllDataSettings(bytes.Length + extraBytesCount),
                    CancellationToken.None).Result;

                MidiAsserts.AreEqual(file, asynchronousFile, true, "Async reading result differs.");
            }

            ClassicAssert.AreEqual(20, file.GetEvents().Count(), "Events count is invalid.");

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => new ReadBytesCountingStream(bytes),
                () => CreateBufferAllDataSettings(bytes.Length - 1));
        }

        [Test]
        public void ReadLazy_MaxBytesToRead_BufferAllData()
        {
            var bytes = GetFileBytes(new TrackChunk(CreateNotes(10)), new UnknownChunk("Abcd"));

            var tokensCount = ReadAllTokens(() => new ReadBytesCountingStream(bytes), CreateBufferAllDataSettings(bytes.Length));
            ClassicAssert.Greater(tokensCount, 20, "Tokens count is invalid.");

            AssertLazyReadingLimitExceeded<TooManyBytesToReadException>(
                () => new ReadBytesCountingStream(bytes),
                CreateBufferAllDataSettings(bytes.Length - 1));
        }

        [Test]
        public void ReadLazy_MaxBytesToRead_BufferAllData_Exceeded()
        {
            var bytes = GetLargeNotesFileBytes();
            var stream = new ReadBytesCountingStream(bytes);

            AssertLazyReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = new ReadBytesCountingStream(bytes),
                CreateBufferAllDataSettings(10000));

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_UnknownChannelEventDataSkipped_EndlessStream()
        {
            var stream = CreateEndlessUnknownChannelEventStream();

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = CreateEndlessUnknownChannelEventStream(),
                CreateUnknownChannelEventDataSkippingSettings);

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void ReadLazy_MaxBytesToRead_UnknownChannelEventDataSkipped_EndlessStream()
        {
            var stream = CreateEndlessUnknownChannelEventStream();

            AssertLazyReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = CreateEndlessUnknownChannelEventStream(),
                CreateUnknownChannelEventDataSkippingSettings());

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_TruncatedData_Ignored([Values] bool nonSeekable, [Values] TruncatedDataType truncatedDataType)
        {
            var bytes = GetTruncatedDataFileBytes(truncatedDataType);
            var maxBytesToRead = GetHeaderChunkBytes(1).Length;

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => CreateStream(bytes, nonSeekable),
                () => CreateTruncatedDataIgnoringSettings(maxBytesToRead));
        }

        [Test]
        public void ReadLazy_MaxBytesToRead_TruncatedData_Ignored([Values] bool nonSeekable, [Values] TruncatedDataType truncatedDataType)
        {
            var bytes = GetTruncatedDataFileBytes(truncatedDataType);
            var maxBytesToRead = GetHeaderChunkBytes(1).Length;

            AssertLazyReadingLimitExceeded<TooManyBytesToReadException>(
                () => CreateStream(bytes, nonSeekable),
                CreateTruncatedDataIgnoringSettings(maxBytesToRead));
        }

        [Test]
        public void Read_MaxBytesToRead_TruncatedData_Ignored_NotExceeded([Values] bool nonSeekable, [Values] TruncatedDataType truncatedDataType)
        {
            var bytes = GetTruncatedDataFileBytes(truncatedDataType);

            ReadWithReadingLimits(
                bytes,
                () => CreateTruncatedDataIgnoringSettings(bytes.Length),
                nonSeekable);

            var tokensCount = ReadAllTokens(
                () => CreateStream(bytes, nonSeekable),
                CreateTruncatedDataIgnoringSettings(bytes.Length));
            ClassicAssert.Greater(tokensCount, 0, "Tokens count is invalid.");
        }

        [Test]
        public void Read_MaxBytesToRead_UnknownChannelEventDataSkippedBeyondStreamEnd()
        {
            var bytes = GetHeaderChunkBytes(1)
                .Concat(TrackChunkIdBytes)
                .Concat(new byte[] { 0, 0, 0, 2 })
                .Concat(new byte[] { 0x00, 0xF3 })
                .ToArray();

            Func<ReadingSettings> createSettings = () => new ReadingSettings
            {
                MaxBytesToRead = bytes.Length,
                UnknownChannelEventPolicy = UnknownChannelEventPolicy.SkipStatusByteAndTwoDataBytes,
                InvalidChunkSizePolicy = InvalidChunkSizePolicy.Ignore,
                MissedEndOfTrackPolicy = MissedEndOfTrackPolicy.Ignore
            };

            var file = ReadWithReadingLimits(bytes, createSettings);
            ClassicAssert.AreEqual(1, file.GetTrackChunks().Count(), "Track chunks count is invalid.");

            var tokensCount = ReadAllTokens(() => new MemoryStream(bytes), createSettings());
            ClassicAssert.AreEqual(3, tokensCount, "Tokens count is invalid.");
        }

        [Test]
        public void Read_MaxBytesToRead_CountedFromInitialStreamPosition()
        {
            const int offset = 10;

            var fileBytes = GetFileBytes(new TrackChunk(CreateNotes(10)));
            var bytes = new byte[offset].Concat(fileBytes).ToArray();

            Func<Stream> createStream = () =>
            {
                var stream = new MemoryStream(bytes);
                stream.Position = offset;
                return stream;
            };

            MidiFile file;
            using (var stream = createStream())
            {
                file = MidiFile.Read(stream, new ReadingSettings { MaxBytesToRead = fileBytes.Length });
            }

            using (var stream = createStream())
            {
                var asynchronousFile = MidiFile.ReadAsync(
                    stream,
                    new ReadingSettings { MaxBytesToRead = fileBytes.Length },
                    CancellationToken.None).Result;

                MidiAsserts.AreEqual(file, asynchronousFile, true, "Async reading result differs.");
            }

            ClassicAssert.AreEqual(20, file.GetEvents().Count(), "Events count is invalid.");

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                createStream,
                () => new ReadingSettings { MaxBytesToRead = fileBytes.Length - 1 });
        }

        [Test]
        public void Read_MaxBytesToRead_EndlessTrackChunk()
        {
            var stream = CreateEndlessNotesStream();

            var exception = AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = CreateEndlessNotesStream(),
                () => new ReadingSettings { MaxBytesToRead = 10000 });

            ClassicAssert.AreEqual(10000, exception.MaxBytesCount, "Max bytes count is invalid.");
            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_SkippedUnknownChunk_EndlessStream()
        {
            var prefix = GetHeaderChunkBytes(0)
                .Concat(UnknownChunkIdBytes)
                .Concat(HugeChunkSizeBytes)
                .ToArray();
            var stream = CreateEndlessStream(prefix, new byte[] { 0 });

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = CreateEndlessStream(prefix, new byte[] { 0 }),
                () => new ReadingSettings { MaxBytesToRead = 10000, UnknownChunkIdPolicy = UnknownChunkIdPolicy.Skip });

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_SkippedExtraTrackChunk_EndlessStream()
        {
            var prefix = GetHeaderChunkBytes(0)
                .Concat(TrackChunkIdBytes)
                .Concat(HugeChunkSizeBytes)
                .ToArray();
            var stream = CreateEndlessStream(prefix, new byte[] { 0 });

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = CreateEndlessStream(prefix, new byte[] { 0 }),
                () => new ReadingSettings { MaxBytesToRead = 10000, ExtraTrackChunkPolicy = ExtraTrackChunkPolicy.Skip });

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_UnreadTrackChunkData_EndlessStream()
        {
            // Track chunk declares huge size but contains End Of Track event so the rest of the data is skipped
            var prefix = GetHeaderChunkBytes(1)
                .Concat(TrackChunkIdBytes)
                .Concat(HugeChunkSizeBytes)
                .Concat(new byte[] { 0x00, 0xFF, 0x2F, 0x00 })
                .ToArray();
            var stream = CreateEndlessStream(prefix, new byte[] { 0 });

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = CreateEndlessStream(prefix, new byte[] { 0 }),
                () => new ReadingSettings { MaxBytesToRead = 10000, InvalidChunkSizePolicy = InvalidChunkSizePolicy.Ignore });

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [Test]
        public void Read_MaxBytesToRead_EventDataDeclaredBeyondLimit()
        {
            var bytes = GetFileWithHugeEvent(EventStatusBytes.Global.NormalSysEx);

            AssertReadingLimitExceeded<TooManyBytesToReadException>(
                () => new NonSeekableMemoryStream(bytes),
                () => new ReadingSettings { MaxBytesToRead = 10000, NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore });
        }

        [Test]
        public void ReadLazy_MaxBytesToRead([Values] bool nonSeekable)
        {
            var bytes = GetFileBytes(new TrackChunk(CreateNotes(10)), new UnknownChunk("Abcd"));

            var tokensCount = ReadAllTokens(() => CreateStream(bytes, nonSeekable), new ReadingSettings { MaxBytesToRead = bytes.Length });
            ClassicAssert.Greater(tokensCount, 20, "Tokens count is invalid.");

            AssertLazyReadingLimitExceeded<TooManyBytesToReadException>(
                () => CreateStream(bytes, nonSeekable),
                new ReadingSettings { MaxBytesToRead = bytes.Length - 1 });
        }

        [Test]
        public void ReadLazy_MaxBytesToRead_EndlessTrackChunk()
        {
            var stream = CreateEndlessNotesStream();

            AssertLazyReadingLimitExceeded<TooManyBytesToReadException>(
                () => stream = CreateEndlessNotesStream(),
                new ReadingSettings { MaxBytesToRead = 10000 });

            ClassicAssert.Less(stream.BytesRead, EndlessStreamMaxBytesRead, "Too many bytes are read.");
        }

        [TestCaseSource(nameof(GetEventsWithData))]
        public void Read_MaxEventDataSize_Exceeded(MidiEvent midiEvent, int dataSize)
        {
            var bytes = GetFileBytes(new TrackChunk(midiEvent.Clone()));

            var exception = AssertReadingLimitExceeded<EventDataTooLargeException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings { MaxEventDataSize = dataSize - 1 });

            ClassicAssert.AreEqual(dataSize, exception.Size, "Size is invalid.");
            ClassicAssert.AreEqual(dataSize - 1, exception.MaxSize, "Max size is invalid.");

            AssertLazyReadingLimitExceeded<EventDataTooLargeException>(
                () => new MemoryStream(bytes),
                new ReadingSettings { MaxEventDataSize = dataSize - 1 });
        }

        [TestCaseSource(nameof(GetEventsWithData))]
        public void Read_MaxEventDataSize_NotExceeded(MidiEvent midiEvent, int dataSize)
        {
            var bytes = GetFileBytes(new TrackChunk(midiEvent.Clone()));

            var file = ReadWithReadingLimits(bytes, () => new ReadingSettings { MaxEventDataSize = dataSize });

            MidiAsserts.AreEqual(midiEvent, file.GetEvents().Single(), true, "Event is invalid.");
        }

        [Test]
        public void Read_MaxEventDataSize_ExceededBeforeDataIsRead()
        {
            var bytes = GetFileWithHugeEvent(EventStatusBytes.Global.Meta, EventStatusBytes.Meta.Text);

            AssertReadingLimitExceeded<EventDataTooLargeException>(
                () => new NonSeekableMemoryStream(bytes),
                () => new ReadingSettings { MaxEventDataSize = 1000, NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore });
        }

        [Test]
        public void Read_MaxDeltaTime_Exceeded()
        {
            var bytes = GetFileBytes(new TrackChunk(
                new TextEvent("A") { DeltaTime = 100 },
                new TextEvent("B") { DeltaTime = 1000 }));

            var exception = AssertReadingLimitExceeded<DeltaTimeTooLargeException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings { MaxDeltaTime = 999 });

            ClassicAssert.AreEqual(1000, exception.DeltaTime, "Delta-time is invalid.");
            ClassicAssert.AreEqual(999, exception.MaxDeltaTime, "Max delta-time is invalid.");

            AssertLazyReadingLimitExceeded<DeltaTimeTooLargeException>(
                () => new MemoryStream(bytes),
                new ReadingSettings { MaxDeltaTime = 999 });
        }

        [Test]
        public void Read_MaxDeltaTime_NotExceeded([Values(1000, 1001)] long maxDeltaTime)
        {
            var bytes = GetFileBytes(new TrackChunk(
                new TextEvent("A") { DeltaTime = 100 },
                new TextEvent("B") { DeltaTime = 1000 }));

            var file = ReadWithReadingLimits(bytes, () => new ReadingSettings { MaxDeltaTime = maxDeltaTime });

            CollectionAssert.AreEqual(new long[] { 100, 1000 }, file.GetEvents().Select(e => e.DeltaTime), "Delta-times are invalid.");
        }

        [Test]
        public void Read_MaxDeltaTime_DeltaTimeExceedsSmfMaximum()
        {
            // Delta-time 0x10000000 encoded as 5-byte VLQ which is beyond the SMF limit (0x0FFFFFFF)
            var trackChunkData = new byte[] { 0x81, 0x80, 0x80, 0x80, 0x00, 0xFF, 0x2F, 0x00 };
            var bytes = GetHeaderChunkBytes(1)
                .Concat(TrackChunkIdBytes)
                .Concat(new byte[] { 0, 0, 0, (byte)trackChunkData.Length })
                .Concat(trackChunkData)
                .ToArray();

            var exception = AssertReadingLimitExceeded<DeltaTimeTooLargeException>(
                () => new MemoryStream(bytes),
                () => new ReadingSettings { MaxDeltaTime = 0x0FFFFFFF, EndOfTrackStoringPolicy = EndOfTrackStoringPolicy.Store });

            ClassicAssert.AreEqual(0x10000000, exception.DeltaTime, "Delta-time is invalid.");
        }

        #endregion

        #region Private methods

        private static IEnumerable<TestCaseData> GetEventsWithData()
        {
            yield return new TestCaseData(new TextEvent("0123456789"), 10);
            yield return new TestCaseData(new NormalSysExEvent(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0xF7 }), 10);
            yield return new TestCaseData(new EscapeSysExEvent(new byte[] { 1, 2, 3, 4, 5 }), 5);
            yield return new TestCaseData(new SequencerSpecificEvent(new byte[] { 1, 2, 3, 4, 5, 6 }), 6);
            yield return new TestCaseData(new SetTempoEvent(100000), 3);
        }

        private static Stream CreateStream(byte[] bytes, bool nonSeekable)
        {
            return nonSeekable
                ? new NonSeekableMemoryStream(bytes)
                : new MemoryStream(bytes);
        }

        private static EndlessStream CreateEndlessStream(byte[] prefix, byte[] pattern)
        {
            return new EndlessStream(prefix, pattern);
        }

        private static EndlessStream CreateEndlessNotesStream()
        {
            var prefix = GetHeaderChunkBytes(1)
                .Concat(TrackChunkIdBytes)
                .Concat(HugeChunkSizeBytes)
                .Concat(FirstNoteOnEventBytes)
                .ToArray();

            return CreateEndlessStream(prefix, RunningStatusNoteOnEventBytes);
        }

        private static EndlessStream CreateEndlessUnknownChannelEventStream()
        {
            // Delta-time 0 and unknown channel event status byte
            var prefix = GetHeaderChunkBytes(1)
                .Concat(TrackChunkIdBytes)
                .Concat(HugeChunkSizeBytes)
                .Concat(new byte[] { 0x00, 0xF3 })
                .ToArray();

            return CreateEndlessStream(prefix, new byte[] { 0 });
        }

        private static ReadingSettings CreateUnknownChannelEventDataSkippingSettings()
        {
            return new ReadingSettings
            {
                MaxBytesToRead = 10000,
                UnknownChannelEventPolicy = UnknownChannelEventPolicy.UseCallback,
                UnknownChannelEventCallback = (statusByte, channel) => UnknownChannelEventAction.SkipData(EndlessStreamMaxBytesRead * 2)
            };
        }

        private static byte[] GetTruncatedDataFileBytes(TruncatedDataType truncatedDataType)
        {
            var headerChunkBytes = GetHeaderChunkBytes(1);

            switch (truncatedDataType)
            {
                case TruncatedDataType.ChunkId:
                    return headerChunkBytes
                        .Concat(TrackChunkIdBytes.Take(2))
                        .ToArray();
                case TruncatedDataType.ChunkSize:
                    return headerChunkBytes
                        .Concat(TrackChunkIdBytes)
                        .Concat(new byte[] { 0, 0 })
                        .ToArray();
                case TruncatedDataType.Event:
                    return headerChunkBytes
                        .Concat(TrackChunkIdBytes)
                        .Concat(new byte[] { 0, 0, 0, 4 })
                        .Concat(FirstNoteOnEventBytes.Take(3))
                        .ToArray();
                default:
                    throw new ArgumentOutOfRangeException(nameof(truncatedDataType), truncatedDataType, "Unknown truncated data type.");
            }
        }

        private static ReadingSettings CreateTruncatedDataIgnoringSettings(long maxBytesToRead)
        {
            return new ReadingSettings
            {
                MaxBytesToRead = maxBytesToRead,
                NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore,
                InvalidChunkSizePolicy = InvalidChunkSizePolicy.Ignore,
                MissedEndOfTrackPolicy = MissedEndOfTrackPolicy.Ignore,
                UnexpectedTrackChunksCountPolicy = UnexpectedTrackChunksCountPolicy.Ignore
            };
        }

        private static ReadingSettings CreateBufferAllDataSettings(long maxBytesToRead)
        {
            return new ReadingSettings
            {
                MaxBytesToRead = maxBytesToRead,
                ReaderSettings = new ReaderSettings { BufferingPolicy = BufferingPolicy.BufferAllData }
            };
        }

        private static byte[] GetLargeNotesFileBytes()
        {
            var prefix = GetHeaderChunkBytes(1)
                .Concat(TrackChunkIdBytes)
                .Concat(HugeChunkSizeBytes)
                .Concat(FirstNoteOnEventBytes);
            var notesBytes = Enumerable
                .Repeat(RunningStatusNoteOnEventBytes, EndlessStreamMaxBytesRead)
                .SelectMany(eventBytes => eventBytes);

            return prefix.Concat(notesBytes).ToArray();
        }

        private static byte[] GetHeaderChunkBytes(ushort tracksNumber)
        {
            return new byte[]
            {
                0x4D, 0x54, 0x68, 0x64,
                0, 0, 0, 6,
                0, 1,
                (byte)(tracksNumber >> 8), (byte)(tracksNumber & 0xFF),
                0, 96
            };
        }

        private static byte[] GetFileBytesWithTracksNumber(ushort tracksNumber, params MidiChunk[] chunks)
        {
            var chunksBytes = GetFileBytes(chunks).Skip(GetHeaderChunkBytes(0).Length);
            return GetHeaderChunkBytes(tracksNumber).Concat(chunksBytes).ToArray();
        }

        private static MidiFile ReadWithReadingLimits(byte[] bytes, Func<ReadingSettings> createSettings, bool nonSeekable = false)
        {
            MidiFile file;

            using (var stream = CreateStream(bytes, nonSeekable))
            {
                file = MidiFile.Read(stream, createSettings());
            }

            using (var stream = CreateStream(bytes, nonSeekable))
            {
                var asynchronousFile = MidiFile.ReadAsync(stream, createSettings(), CancellationToken.None).Result;
                MidiAsserts.AreEqual(file, asynchronousFile, true, "Async reading result differs.");
            }

            return file;
        }

        private static TException AssertReadingLimitExceeded<TException>(Func<Stream> createStream, Func<ReadingSettings> createSettings)
            where TException : Exception
        {
            TException exception;

            using (var stream = createStream())
            {
                exception = Assert.Throws<TException>(
                    () => MidiFile.Read(stream, createSettings()),
                    "Reading did not throw expected exception.")!;
            }

            using (var stream = createStream())
            {
                var aggregateException = Assert.Throws<AggregateException>(
                    () => MidiFile.ReadAsync(stream, createSettings(), CancellationToken.None).Wait(),
                    "Async reading did not throw.");

                ClassicAssert.IsInstanceOf<TException>(aggregateException!.InnerException, "Async reading exception type is invalid.");
                ClassicAssert.AreEqual(exception.Message, aggregateException.InnerException!.Message, "Async reading exception message differs.");
            }

            return exception;
        }

        private static int ReadAllTokens(Func<Stream> createStream, ReadingSettings settings)
        {
            var tokensCount = 0;

            using (var stream = createStream())
            using (var tokensReader = MidiFile.ReadLazy(stream, settings))
            {
                while (tokensReader.ReadToken() != null)
                {
                    tokensCount++;
                }
            }

            var asynchronousTokensCount = 0;

            using (var stream = createStream())
            using (var tokensReader = MidiFile.ReadLazyAsync(stream, settings, CancellationToken.None).Result)
            {
                while (tokensReader.ReadTokenAsync(CancellationToken.None).Result != null)
                {
                    asynchronousTokensCount++;
                }
            }

            ClassicAssert.AreEqual(tokensCount, asynchronousTokensCount, "Async lazy reading returned different count of tokens.");
            return tokensCount;
        }

        private static void AssertLazyReadingLimitExceeded<TException>(Func<Stream> createStream, ReadingSettings settings)
            where TException : Exception
        {
            using (var stream = createStream())
            using (var tokensReader = MidiFile.ReadLazy(stream, settings))
            {
                Assert.Throws<TException>(
                    () =>
                    {
                        while (tokensReader.ReadToken() != null)
                        {
                        }
                    },
                    "Lazy reading did not throw expected exception.");
            }

            using (var stream = createStream())
            using (var tokensReader = MidiFile.ReadLazyAsync(stream, settings, CancellationToken.None).Result)
            {
                var aggregateException = Assert.Throws<AggregateException>(
                    () =>
                    {
                        while (tokensReader.ReadTokenAsync(CancellationToken.None).Result != null)
                        {
                        }
                    },
                    "Async lazy reading did not throw.");

                ClassicAssert.IsInstanceOf<TException>(aggregateException!.InnerException, "Async lazy reading exception type is invalid.");
            }
        }

        #endregion
    }
}
