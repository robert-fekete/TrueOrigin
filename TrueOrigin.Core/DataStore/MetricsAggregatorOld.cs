namespace TrueOrigin.Core.DataStore
{
    internal class MetricsAggregatorOld
    {
        private long min = long.MaxValue;
        private long max = long.MinValue;
        private long sum = 0;
        private long count = 0;

        public MetricsAggregatorOld(DateTime bucketStart, long subTopicId)
        {
            BucketStart = bucketStart;
            SubTopicId = subTopicId;
        }

        public DateTime BucketStart { get; }
        public long SubTopicId { get; }

        public DataPoint GetDataPoint(string @namespace, string topic, string instance, string type)
        {
            return new DataPoint(@namespace, topic, instance, type, BucketStart, min, max, sum, count);
        }

        internal void Aggregate(MetricDataBuffer data)
        {
            min = Math.Min(min, data.Value);
            max = Math.Max(max, data.Value);
            sum = sum + data.Value;
            count = count + 1;
        }
    }
}
