namespace TrueOrigin.Core.DataStore
{
    internal class InMemoryStore : IMetricsStore
    {
        private readonly Dictionary<(string, string), InMemoryTopicStore> stores = new();
        private readonly BucketStartTimeConverter timeConverter;

        public InMemoryStore(BucketStartTimeConverter timeConverter)
        {
            this.timeConverter = timeConverter;
        }

        public Task<MetricsAggregator> GetAggregator(string @namespace, string topic, string instance, string type, DateTime timestamp, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var key = (@namespace, topic);

            if (!stores.ContainsKey(key))
            {
                stores[key] = new(timeConverter);
            }

            return stores[key].GetAggregator(instance, type, timestamp, bucketSize, cancellationToken);
        }

        public Task UpdateAggregator(string @namespace, string topic, BucketSize bucketSize, MetricsAggregator aggregator, CancellationToken cancellationToken)
        {
            var key = (@namespace, topic);

            if (!stores.ContainsKey(key))
            {
                throw new InvalidOperationException($"Topic store doesn't exist {@namespace}:{topic}");
            }

            return stores[key].UpdateAggregator(bucketSize, aggregator, cancellationToken);
        }

        public Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var key = (@namespace, topic);

            if (!stores.ContainsKey(key))
            {
                throw new InvalidOperationException($"Topic store doesn't exist {@namespace}:{topic}");
            }

            return stores[key].Query(from, to, bucketSize, cancellationToken);
        }
    }
}
