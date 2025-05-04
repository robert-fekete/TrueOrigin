using Common.Primitives.Log;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore.Cache;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class FileMetricsStore : IMetricsStore
    {
        private readonly MetricsStoreConfiguration config;
        private readonly TopicCache topicCache;
        private readonly MetricDefinitionCache metricDefinitionCache;
        private readonly SegmentFileFactory segmentFileFactory;
        private readonly BucketStartTimeConverter timeConverter;
        private readonly ILogger logger;

        public FileMetricsStore(MetricsStoreConfiguration config,
                                TopicCache topicCache,
                                MetricDefinitionCache metricDefinitionCache,
                                SegmentFileFactory segmentFileFactory,
                                BucketStartTimeConverter timeConverter,
                                ILogger logger)
        {
            this.config = config;
            this.topicCache = topicCache;
            this.metricDefinitionCache = metricDefinitionCache;
            this.segmentFileFactory = segmentFileFactory;
            this.timeConverter = timeConverter;
            this.logger = logger;
        }

        public async Task Aggregate(MetricDataBuffer data, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var segmentFileDate = timeConverter.CalculateSegmentFileDate(data.Timestamp);
            using (var segmentFile = segmentFileFactory.GetOrCreateSegmentFile(data.Namespace, data.Topic, bucketSize, segmentFileDate))
            {
                var bucketStart = timeConverter.CalculateBucketStart(data.Timestamp, bucketSize);
                var topicId = await topicCache.GetId(data.Namespace, data.Topic, cancellationToken);
                var metricDefinitionId = await metricDefinitionCache.GetId(topicId, data.Instance, data.Type, cancellationToken);
                try
                {
                    await segmentFile.Aggregate(bucketStart, metricDefinitionId, data.Value, cancellationToken);
                }
                catch (InvalidOperationException ex)
                {
                    await logger.LogErrorAsync($"Possible data corruption in segment file: {segmentFile.FilePath}", ex, cancellationToken);
                }
                segmentFile.Close();
            }
        }

        public async Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            var results = new List<DataPoint>();
            for(var iterDate = from.Date; iterDate <= to.Date; iterDate = iterDate.AddDays(1))
            {
                var aggregators = await QuerySegmentFile(@namespace, topic, bucketSize, from, to, iterDate, cancellationToken);
                foreach(var aggregator in aggregators)
                {
                    (var topicId, var instance, var type) = await metricDefinitionCache.GetValue(aggregator.MetricDefinitionId, cancellationToken);
                    var dataPoint = aggregator.ToDataPoint(@namespace, topic, instance, type);

                    results.Add(dataPoint);
                }
            }

            return results;
        }

        private async Task<IEnumerable<MetricAggregatorBuffer>> QuerySegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime from, DateTime to, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            SegmentFile? segmentFile = null;
            try
            {
                (var exists, segmentFile) = segmentFileFactory.TryGetSegmentFile(@namespace, topic, bucketSize, segmentFileDate, cancellationToken);
                if (!exists || segmentFile is null)
                {
                    return Enumerable.Empty<MetricAggregatorBuffer>();
                }

                var dataPoints = await segmentFile.GetDataPoints(from, to, cancellationToken);
                segmentFile.Close();

                return dataPoints;
            }
            finally
            {
                segmentFile?.Dispose();
            }
        }
    }
}
