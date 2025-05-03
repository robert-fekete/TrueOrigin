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
            using (var segmentFile = segmentFileFactory.GetOrCreateSegmentFile(data.Namespace, data.Topic, bucketSize, data.Timestamp))
            {
                var bucketStart = timeConverter.CalculateBucketStart(data.Timestamp, bucketSize);
                var topicId = await topicCache.GetId(data.Namespace, data.Topic, cancellationToken);
                var metricDefinitionId = await metricDefinitionCache.GetId(topicId, data.Instance, data.Type, cancellationToken);
                try
                {
                    await segmentFile.Aggregate(bucketStart, metricDefinitionId, data.Value, cancellationToken);
                }
                catch(InvalidOperationException ex)
                {
                    await logger.LogErrorAsync($"Possible data corruption in segment file: {segmentFile.FilePath}", ex, cancellationToken);
                }
                segmentFile.Close();
            }
        }

        public Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
