namespace TrueOrigin.Core.DataStore
{
    internal class InMemoryTopicStore
    {
        private readonly Dictionary<BucketSize, Dictionary<(DateTime, long), MetricsAggregatorOld>> store = new();
        private readonly BucketStartTimeConverter timeConverter;

        public InMemoryTopicStore(BucketStartTimeConverter timeConverter)
        {
            foreach(BucketSize bucketSize in Enum.GetValues(typeof(BucketSize)))
            {
                store[bucketSize] = new();
            }

            this.timeConverter = timeConverter;
        }

        public Task<MetricsAggregatorOld> GetAggregator(long subTopicId, DateTime timestamp, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var buckets = store[bucketSize];
            var bucketStart = timeConverter.CalculateBucketStart(timestamp, bucketSize);
            var key = (bucketStart, subTopicId);

            if (!buckets.ContainsKey(key))
            {
                buckets[key] = new(bucketStart, subTopicId);
            }

            return Task.FromResult(buckets[key]);
        }

        public Task UpdateAggregator(BucketSize bucketSize, MetricsAggregatorOld aggregator, CancellationToken cancellationToken)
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

        internal Task<IEnumerable<MetricsAggregatorOld>> Query(DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var result = new List<MetricsAggregatorOld>();
            var buckets = store[bucketSize];

            foreach(var key in buckets.Keys)
            {
                (var bucketStart, var _) = key;
                if (bucketStart < from || to < bucketStart)
                {
                    continue;
                }
                result.Add(buckets[key]);
            }

            return Task.FromResult<IEnumerable<MetricsAggregatorOld>>(result);
        }
    }
}
