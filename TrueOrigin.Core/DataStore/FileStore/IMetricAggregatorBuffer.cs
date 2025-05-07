namespace TrueOrigin.Core.DataStore.FileStore
{
    public interface IMetricAggregatorBuffer
    {
        DateTime BucketStartTimestamp { get; }
        long MetricDefinitionId { get; }
        int TotalSize { get; }
        int Version { get; }

        void Aggregate(long value);
        void Deserialize(ReadOnlySpan<byte> buffer);
        void Reset(DateTime bucketStartTimestamp, long metricDefinitionId);
        void Serialize(byte[] dataBuffer);
        DataPoint ToDataPoint(string @namespace, string topic, string instance, string type);
    }
}