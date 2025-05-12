using System.Buffers.Binary;
using System.IO.MemoryMappedFiles;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SafeMemoryMappedFileReader : IDisposable
    {
        private readonly int recordSize;
        private readonly IParser<MetricAggregatorBufferV1> recordParser = new RecordParser();
        private readonly IParser<DateTime> dateParser = new DateParser();

        private readonly int fileBeginning;
        private readonly int bufferSize;
        private readonly string filePath;
        private readonly long length = 0;
        private readonly byte[] buffer;

        private MemoryMappedViewAccessor accessor;
        private MemoryMappedFile memoryMappedFile;

        private SafeMemoryMappedFileReader(MemoryMappedFile memoryMappedFile,
                                           int start,
                                           long end,
                                           int recordSize,
                                           int batchSize,
                                           string filePath)
        {
            this.memoryMappedFile = memoryMappedFile;
            this.fileBeginning = start;
            this.recordSize = recordSize;
            this.bufferSize = batchSize * recordSize;
            this.filePath = filePath;

            buffer = new byte[this.bufferSize];
            length = end - fileBeginning;
            accessor = CreateAccessor();
        }

        public SafeMemoryMappedFileReader(MemoryMappedFile memoryMappedFile, int start, long end, int batchSize, string filePath)
            : this(memoryMappedFile, start, end, MetricAggregatorBufferV1.TOTAL_SIZE, batchSize, filePath)
        { }

        public SafeMemoryMappedFileReader(MemoryMappedFile memoryMappedFile, ISegmentFileHeader header, long maxLength, int batchSize, string filePath)
            : this(memoryMappedFile, header.HeaderSize, Math.Min(header.LastBucketOffset, maxLength), header.RecordSize, batchSize, filePath)
        { }

        public string FilePath => filePath;
        public long Length => length;  // Should be same as accessor.Capacity

        public IEnumerable<MetricAggregatorBufferV1> ReadBuckets(int startIndex)
        {
            return ReadRecord(startIndex, recordSize, recordParser);
        }

        public IEnumerable<DateTime> ReadBucketStartDates(int startIndex)
        {
            return ReadRecord(startIndex, 8, dateParser);
        }

        private IEnumerable<T> ReadRecord<T>(int startIndex, int readSize, IParser<T> parser)
        {
            var startOffset = startIndex * recordSize;
            for (var offset = startOffset; offset < length; offset += buffer.Length)
            {
                var readAsk = (int) Math.Min(length - offset, buffer.Length);
                var readCount = accessor.ReadArray(offset, buffer, 0, readAsk);

                for (int bufferOffset = 0; bufferOffset < readCount; bufferOffset += recordSize)
                {
                    var result = parser.Parse(buffer.AsSpan(bufferOffset, readSize));

                    yield return result;
                }
            }
        }

        public ReadOnlySpan<byte> ReadRaw(int offset, int length, out int newOffset)
        {
            var readAsk = length;
            if (offset >= accessor.Capacity)
            {
                throw new IndexOutOfRangeException($"Offset {offset} is outside of the file. Capacity[{accessor.Capacity}]");
            }

            var readAskCapped = Math.Min(buffer.Length, readAsk);
            var safeReadAsk = (int)Math.Min(this.length - offset, readAskCapped);
            var readCount = accessor.ReadArray(offset, buffer, 0, safeReadAsk);

            var resultLength = Math.Min(readCount, safeReadAsk);
            newOffset = offset + resultLength;
            return buffer.AsSpan(0, resultLength);
        }

        private MemoryMappedViewAccessor CreateAccessor()
        {
            /// Note: Creating the accessor is tricky 
            /// 1. Even though we only Read we need ReadWrite File access as the underlying stream is ReadWrite
            /// 2. It's important that length is not larger than the Length of the underlying file stream, when
            ///    opening the view accessor. Otherwise you'll get an UnauthorizedAccessException
            ///    See more details in MemoryMappedFileDoc.md

            //logger.LogDebug($"Reader: Opening mmf from {FilePath}");
            var accessor = memoryMappedFile.CreateViewAccessor(fileBeginning, length, MemoryMappedFileAccess.ReadWrite);
            return accessor;
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref accessor, null!)?.Dispose();
            Interlocked.Exchange(ref memoryMappedFile, null!)?.Dispose();
        }

        private interface IParser<T>
        {
            T Parse(ReadOnlySpan<byte> buffer);
        }

        private class RecordParser : IParser<MetricAggregatorBufferV1>
        {
            public MetricAggregatorBufferV1 Parse(ReadOnlySpan<byte> buffer)
            {
                var agg = new MetricAggregatorBufferV1();
                agg.Deserialize(buffer);

                return agg;
            }
        }

        private class DateParser : IParser<DateTime>
        {
            public DateTime Parse(ReadOnlySpan<byte> buffer)
            {
                var ticks = BinaryPrimitives.ReadInt64BigEndian(buffer);
                return new DateTime(ticks, DateTimeKind.Utc);
            }
        }
    }
}
