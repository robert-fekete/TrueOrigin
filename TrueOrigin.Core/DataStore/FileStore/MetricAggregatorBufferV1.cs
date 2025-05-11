using System.Buffers.Binary;

namespace TrueOrigin.Core.DataStore.FileStore
{
    // TODO Rename this to MetricBucketBufferV1
    public class MetricAggregatorBufferV1
    {
        public const int TOTAL_SIZE = 6 * 8;

        private long min;
        private long max;
        private long sum;
        private long count;

        public MetricAggregatorBufferV1()
        {
            ResetValues();
        }

        public DateTime BucketStartTimestamp { get; private set; }
        public long MetricDefinitionId { get; private set; }

        public void Aggregate(long value)
        {
            min = Math.Min(min, value);
            max = Math.Max(max, value);
            sum = sum + value;
            count = count + 1;
        }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {
            var offset = 0;
            (offset, var ticks) = ReadLong(offset, buffer);
            BucketStartTimestamp = new DateTime(ticks, DateTimeKind.Utc);

            (offset, MetricDefinitionId) = ReadLong(offset, buffer);
            (offset, min) = ReadLong(offset, buffer);
            (offset, max) = ReadLong(offset, buffer);
            (offset, sum) = ReadLong(offset, buffer);
            (offset, count) = ReadLong(offset, buffer);
        }

        public void Serialize(byte[] dataBuffer)
        {
            var offset = 0;
            offset = WriteLong(offset, dataBuffer, BucketStartTimestamp.Ticks);
            offset = WriteLong(offset, dataBuffer, MetricDefinitionId);
            offset = WriteLong(offset, dataBuffer, min);
            offset = WriteLong(offset, dataBuffer, max);
            offset = WriteLong(offset, dataBuffer, sum);
            offset = WriteLong(offset, dataBuffer, count);
        }

        public DataPoint ToDataPoint(string @namespace, string topic, string instance, string type)
        {
            return new DataPoint(@namespace, topic, instance, type, BucketStartTimestamp, min, max, sum, count);
        }

        public void Reset(DateTime bucketStartTimestamp, long metricDefinitionId)
        {
            BucketStartTimestamp = bucketStartTimestamp;
            MetricDefinitionId = metricDefinitionId;
            ResetValues();
        }

        private void ResetValues()
        {
            min = long.MaxValue;
            max = long.MinValue;
            sum = 0;
            count = 0;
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

        public override string ToString()
        {
            return $"{BucketStartTimestamp}@ID{MetricDefinitionId}: {min}/{max}/{sum}/{count}";
        }
    }
}
