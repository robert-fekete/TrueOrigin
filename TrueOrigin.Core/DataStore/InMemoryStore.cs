//using TrueOrigin.Core.DataStore.Cache;

//namespace TrueOrigin.Core.DataStore
//{
//    internal class InMemoryStore : IMetricsStore
//    {
//        private readonly Dictionary<(string, string), InMemoryTopicStore> stores = new();
//        private readonly TopicCache topicCache;
//        private readonly MetricDefinitionCache metricDefinitionCache;
//        private readonly BucketStartTimeConverter timeConverter;

//        public InMemoryStore(TopicCache topicCache, MetricDefinitionCache metricDefinitionCache, BucketStartTimeConverter timeConverter)
//        {
//            this.topicCache = topicCache;
//            this.metricDefinitionCache = metricDefinitionCache;
//            this.timeConverter = timeConverter;
//        }

//        public async Task<MetricsAggregator> GetAggregator(string @namespace, string topic, string instance, string type, DateTime timestamp, BucketSize bucketSize, CancellationToken cancellationToken)
//        {
//            var key = (@namespace, topic);

//            if (!stores.ContainsKey(key))
//            {
//                stores[key] = new(timeConverter);
//            }

//            var topicId = await topicCache.GetId(@namespace, topic, cancellationToken);
//            var subTopicId = await metricDefinitionCache.GetId(topicId, instance, type, cancellationToken);

//            return await stores[key].GetAggregator(subTopicId, timestamp, bucketSize, cancellationToken);
//        }

//        public Task UpdateAggregator(string @namespace, string topic, BucketSize bucketSize, MetricsAggregator aggregator, CancellationToken cancellationToken)
//        {
//            var key = (@namespace, topic);

//            if (!stores.ContainsKey(key))
//            {
//                throw new InvalidOperationException($"Topic store doesn't exist {@namespace}:{topic}");
//            }

//            return stores[key].UpdateAggregator(bucketSize, aggregator, cancellationToken);
//        }

//        public async Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
//        {
//            var key = (@namespace, topic);

//            if (!stores.ContainsKey(key))
//            {
//                return Enumerable.Empty<DataPoint>();
//            }

//            var aggregators = await stores[key].Query(from, to, bucketSize, cancellationToken);
//            var tasks = aggregators.Select(async a => await ConvertToDataPoint(a, cancellationToken));

//            return await Task.WhenAll(tasks);
//        }

//        private async Task<DataPoint> ConvertToDataPoint(MetricsAggregator aggregator, CancellationToken cancellationToken)
//        {
//            (var topicId, var instance, var type) = await metricDefinitionCache.GetValue(aggregator.SubTopicId, cancellationToken);
//            (var @namespace, var topic) = await topicCache.GetValue(topicId, cancellationToken);

//            return aggregator.GetDataPoint(@namespace, topic, instance, type);
//        }
//    }
//}
