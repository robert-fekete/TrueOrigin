using Common.Core.Utils;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.DataStore;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.Core.Query;

namespace TrueOrigin.Core
{
    internal class MetricsService : IMetricsService
    {
        private readonly Array bucketSizes;

        private IMetricsStore metricStore;
        private readonly ICatalogService catalogService;
        private volatile bool isDisposed = false;

        public MetricsService(IMetricsStore metricsStore, ICatalogService catalogService)
        {
            this.metricStore = metricsStore;
            this.catalogService = catalogService;
            bucketSizes = Enum.GetValues(typeof(BucketSize));
        }

        public async Task Insert(IMetricData data, CancellationToken cancellationToken)
        {
            foreach (BucketSize bucketSize in bucketSizes)
            {
                await metricStore.Aggregate(data, bucketSize, cancellationToken);
                //var aggregator = await metricStore.GetAggregator(data.Namespace, data.Topic, data.Instance, data.Type, data.Timestamp, bucketSize, cancellationToken);
                //aggregator.Aggregate(data);
                //await metricStore.UpdateAggregator(data.Namespace, data.Topic, bucketSize, aggregator, cancellationToken);
            }
        }

        public async Task<QueryResult> Query(string @namespace,
                                             string topic,
                                             DateTime from,
                                             DateTime to,
                                             BucketSize bucketSize,
                                             Optional<PagingToken> pagingToken,
                                             int pageSize,
                                             CancellationToken cancellationToken)
        {
            var result = await metricStore.Query(@namespace, topic, from, to, bucketSize, pagingToken, pageSize, cancellationToken);
            return result;
        }

        public async Task<QueryResult> Query(long topicId,
                                             DateTime from,
                                             DateTime to,
                                             BucketSize bucketSize,
                                             Optional<PagingToken> pagingToken,
                                             int pageSize,
                                             CancellationToken cancellationToken)
        {
            var topic = await catalogService.GetTopic(topicId, cancellationToken);
            if (topic is null)
            {
                return new QueryResult(new DataPoint[0], Optional.Empty<PagingToken>());
            }
            var result = await metricStore.Query(topic.Namespace, topic.Topic, from, to, bucketSize, pagingToken, pageSize, cancellationToken);
            return result;
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref metricStore, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }

        public async Task<IEnumerable<MetricTopic>> QueryAllTopics(bool onlyEnabled, CancellationToken cancellationToken)
        {
            var topics = await catalogService.GetAllTopics(cancellationToken);
            var dimensions = await catalogService.GetAllDimensions(cancellationToken);
            var dimensionsMap = dimensions.GroupBy(d => d.TopicId)
                                          .ToDictionary(g => g.Key, g => g.OrderBy(d => d.Dimensions));

            var result = new List<MetricTopic>();
            foreach (var topic in topics)
            {
                if (onlyEnabled && topic.IsDisabled)
                {
                    continue;
                }

                var relatedDimensions = dimensionsMap.ContainsKey(topic.Id) ? dimensionsMap[topic.Id] : Enumerable.Empty<DimensionsEntry>();
                var dimensionsDtos = relatedDimensions.Where(d => !onlyEnabled || !d.IsDisabled).Select(d => new MetricDimensions()
                {
                    Id = d.Id,
                    TopicId = d.TopicId,
                    Dimensions = string.IsNullOrEmpty(d.Dimensions) ? "(default)" : d.Dimensions,
                    Disabled = d.IsDisabled
                });

                result.Add(new MetricTopic()
                {
                    Id = topic.Id,
                    Namespace = topic.Namespace,
                    Topic = topic.Topic,
                    Dimensions = dimensionsDtos,
                    Disabled = topic.IsDisabled
                });
            }

            var sortedResult = result.OrderBy(t => t.Namespace).ThenBy(t => t.Topic);
            return sortedResult;
        }
    }
}
