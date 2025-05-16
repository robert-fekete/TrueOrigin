using System.Buffers.Binary;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileHeaderV1 : ISegmentFileHeader
    {
        public const int HEADER_DATA_SIZE = 1 + 1 + 1 + 1 + 4 + 8 + 4 + 4;
        public const int HEADER_SIZE = HEADER_DATA_SIZE + 6 + 18;
        public int Size => HEADER_DATA_SIZE;
        public byte Version { get; private set; }
        public byte IsCommitted { get; private set; }
        public bool IsSealed { get; private set; }
        public byte Reserved { get; private set; }
        public int RecordSize { get; private set; }
        public DateTime LastBucketStart { get; private set; }
        public int LastBucketOffset { get; private set; }
        public int NumberOfRecordsInLastBucket { get; private set; }
        public int FirstBucketOffset => HEADER_SIZE;
        public int EndOfData => LastBucketOffset + NumberOfRecordsInLastBucket * RecordSize;

        public SegmentFileHeaderV1()
        {
            Version = 1;
            IsCommitted = 1;
            IsSealed = false;
            Reserved = 0;
            RecordSize = MetricBucketBuffer.TOTAL_SIZE;
            LastBucketStart = DateTime.MinValue;
            LastBucketOffset = FirstBucketOffset;
            NumberOfRecordsInLastBucket = 0;
        }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {
            if (buffer.Length < HEADER_SIZE)
            {
                throw new ArgumentException($"Buffer size {buffer.Length} is too small compared to header ({HEADER_SIZE} bytes). Data might be missing from buffer");
            }

            var offset = 0;
            (offset, Version) = ReadByte(offset, buffer);
            (offset, IsCommitted) = ReadByte(offset, buffer);
            (offset, var isSealedByte) = ReadByte(offset, buffer);
            IsSealed = isSealedByte == 1;
            (offset, Reserved) = ReadByte(offset, buffer);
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
            offset = WriteByte(offset, buffer, Version);
            offset = WriteByte(offset, buffer, IsCommitted);
            offset = WriteByte(offset, buffer, IsSealed ? (byte)1 : (byte)0);
            offset = WriteByte(offset, buffer, Reserved);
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

        private static (int, byte) ReadByte(int offset, ReadOnlySpan<byte> buffer)
        {
            var value = buffer[offset];
            return (offset + 1, value);
        }

        private static int WriteByte(int offset, Span<byte> buffer, byte value)
        {
            buffer[offset] = value;
            return offset + 1;
        }
    }
}
