using System.Buffers.Binary;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileHeaderV1 : ISegmentFileHeader
    {
        public const int HEADER_SIZE = 4 + 8 + 4 + 4;
        public int HeaderSize => HEADER_SIZE + 1 + 1; // +1 for Version and +1 for IsCommitted
        public int RecordSize { get; private set; }
        public DateTime LastBucketStart { get; private set; }
        public int LastBucketOffset { get; private set; }
        public int NumberOfRecordsInLastBucket { get; private set; }
        public int EndOfData => LastBucketOffset + NumberOfRecordsInLastBucket * RecordSize;

        public SegmentFileHeaderV1()
        {
            RecordSize = MetricAggregatorBufferV1.TOTAL_SIZE;
            LastBucketStart = DateTime.MinValue;
            LastBucketOffset = HeaderSize;
            NumberOfRecordsInLastBucket = 0;
        }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {
            if (buffer.Length < HEADER_SIZE)
            {
                throw new ArgumentException($"Buffer size {buffer.Length} is too small compared to header ({HEADER_SIZE} bytes). Data might be missing from buffer");
            }

            var offset = 0;
            (offset, RecordSize) = ReadInt(offset, buffer);
            (offset, var ticks) = ReadLong(offset, buffer);
            LastBucketStart = new DateTime(ticks, DateTimeKind.Utc);
            (offset, LastBucketOffset) = ReadInt(offset, buffer);
            (offset, NumberOfRecordsInLastBucket) = ReadInt(offset, buffer);
        }

        public void Serialize(Span<byte> buffer)
        {
            if (buffer.Length < HEADER_SIZE)
            {
                throw new ArgumentException($"Buffer size {buffer.Length} is not enough for header ({HEADER_SIZE} bytes)");
            }

            var offset = 0;
            offset = WriteInt(offset, buffer, RecordSize);
            offset = WriteLong(offset, buffer, LastBucketStart.Ticks);
            offset = WriteInt(offset, buffer, LastBucketOffset);
            offset = WriteInt(offset, buffer, NumberOfRecordsInLastBucket);
        }

        private static (int, long) ReadLong(int offset, ReadOnlySpan<byte> buffer)
        {
            var value = BinaryPrimitives.ReadInt64BigEndian(buffer.Slice(offset, 8));
            return (offset + 8, value);
        }

        private static int WriteLong(int offset, Span<byte> buffer, long value)
        {
            BinaryPrimitives.WriteInt64BigEndian(buffer.Slice(offset, 8), value);
            return offset + 8;
        }

        private static (int, int) ReadInt(int offset, ReadOnlySpan<byte> buffer)
        {
            var value = BinaryPrimitives.ReadInt32BigEndian(buffer.Slice(offset, 4));
            return (offset + 4, value);
        }

        private static int WriteInt(int offset, Span<byte> buffer, int value)
        {
            BinaryPrimitives.WriteInt32BigEndian(buffer.Slice(offset, 4), value);
            return offset + 4;
        }
    }
}
