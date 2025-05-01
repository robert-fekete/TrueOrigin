namespace TrueOrigin.Core.DataStore
{
    internal class InMemoryTopicStore
    {
        private readonly InMemorySubtopicCache cache = new();
        private readonly Dictionary<BucketSize, Dictionary<(DateTime, long), MetricsAggregator>> store = new();
        private readonly BucketStartTimeConverter timeConverter;

        public InMemoryTopicStore(BucketStartTimeConverter timeConverter)
        {
            foreach(BucketSize bucketSize in Enum.GetValues(typeof(BucketSize)))
            {
                store[bucketSize] = new();
            }

            this.timeConverter = timeConverter;
        }

        public Task<MetricsAggregator> GetAggregator(string instance, string type, DateTime timestamp, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var buckets = store[bucketSize];
            var bucketStart = timeConverter.CalculateBucketStart(timestamp, bucketSize);
            var subTopicId = cache.GetSubtopicId(instance, type);
            var key = (bucketStart, subTopicId);

            if (!buckets.ContainsKey(key))
            {
                buckets[key] = new(bucketStart, subTopicId);
            }

            return Task.FromResult(buckets[key]);
        }

        public Task UpdateAggregator(BucketSize bucketSize, MetricsAggregator aggregator, CancellationToken cancellationToken)
        {
            var buckets = store[bucketSize];
            var key = (aggregator.BucketStart, aggregator.SubTopicId);

            if (!buckets.ContainsKey(key))
            {
                throw new InvalidOperationException($"Aggregator is not in the bucket {aggregator.BucketStart}:{aggregator.SubTopicId}");
            }

            buckets[key] = aggregator;

            return Task.FromResult(buckets[key]);
        }

        internal Task<IEnumerable<DataPoint>> Query(DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var result = new List<DataPoint>();
            var buckets = store[bucketSize];

            foreach(var key in buckets.Keys)
            {
                (var bucketStart, var subTopicId) = key;
                if (bucketStart < from || to < bucketStart)
                {
                    continue;
                }
                (var instance, var type) = cache.GetNames(subTopicId);
                result.Add(buckets[key].GetDataPoint(instance, type));                
            }

            return Task.FromResult<IEnumerable<DataPoint>>(result);
        }
    }
}
