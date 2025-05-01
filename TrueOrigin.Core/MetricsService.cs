using TrueOrigin.Core.DataStore;

namespace TrueOrigin.Core
{
    internal class MetricsService : IMetricsService
    {
        private readonly Array bucketSizes;
        private readonly IMetricsStore metricsStorage;

        public MetricsService(IMetricsStore metricsStorage)
        {
            this.metricsStorage = metricsStorage;
            bucketSizes = Enum.GetValues(typeof(BucketSize));
        }

        public async Task Insert(MetricDataBuffer data, CancellationToken cancellationToken)
        {
            foreach (BucketSize bucketSize in bucketSizes)
            {
                var aggregator = await metricsStorage.GetAggregator(data.Namespace, data.Topic, data.Instance, data.Type, data.Timestamp, bucketSize, cancellationToken);
                aggregator.Aggregate(data);
                await metricsStorage.UpdateAggregator(data.Namespace, data.Topic, bucketSize, aggregator, cancellationToken);
            }
        }

        public async Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            return await metricsStorage.Query(@namespace, topic, from, to, bucketSize, cancellationToken);
        }
    }
}
