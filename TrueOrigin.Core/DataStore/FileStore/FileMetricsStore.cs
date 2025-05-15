using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.LifeCycle;
using TrueOrigin.Core.DataStore.FileStore.Serialization;
using TrueOrigin.Core.Exceptions;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class FileMetricsStore : IMetricsStore
    {
        private readonly TopicCache topicCache;
        private readonly MetricDefinitionCache metricDefinitionCache;
        private readonly ISegmentFileSealer fileSealer;
        private readonly BucketStartTimeConverter timeConverter;
        private readonly ILogger logger;

        private ISegmentFileAccessCache segmentFileAccessCache;

        private volatile bool isDisposed = false;

        public FileMetricsStore(TopicCache topicCache,
                                MetricDefinitionCache metricDefinitionCache,
                                ISegmentFileAccessCache segmentFileAccessCache,
                                ISegmentFileSealer fileSealer,
                                BucketStartTimeConverter timeConverter,
                                ILogger logger)
        {
            this.topicCache = topicCache;
            this.metricDefinitionCache = metricDefinitionCache;
            this.segmentFileAccessCache = segmentFileAccessCache;
            this.fileSealer = fileSealer;
            this.timeConverter = timeConverter;
            this.logger = logger;
        }

        public async Task Aggregate(MetricDataBuffer data, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            Exception innerException;
            try
            {
                var segmentFileDate = timeConverter.CalculateSegmentFileDate(data.Timestamp);
                await fileSealer.SealFileIfNeeded(data.Namespace, data.Topic, bucketSize, segmentFileDate, cancellationToken);
                
                using (var lease = await segmentFileAccessCache.GetOrCreateAggregator(data.Namespace, data.Topic, bucketSize, segmentFileDate, cancellationToken))
                {
                    var aggregator = lease.Value;
                    await aggregator.InitAsync(cancellationToken);

                    var topicId = await topicCache.GetId(data.Namespace, data.Topic, cancellationToken);
                    var metricDefinitionId = await metricDefinitionCache.GetId(topicId, data.Instance, data.Type, cancellationToken);
                    var bucketStart = timeConverter.CalculateBucketStart(data.Timestamp, bucketSize);

                    await aggregator.Aggregate(bucketStart, metricDefinitionId, data.Value, cancellationToken);
                    return;
                }
            }
            catch (ObjectDisposedException ex)
            {
                await logger.LogErrorAsync($"[Aggregate] {ex.ObjectName} was used after being disposed. Retry should help", ex, cancellationToken);
                innerException = ex;
            }
            catch (DataCorruptionException ex)
            {
                await logger.LogErrorAsync($"Possible data corruption in segment file.", ex, cancellationToken);
                innerException = ex;
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"[Aggregate] Unexpected excetpion", ex, cancellationToken);
                innerException = ex;
            }

            await logger.LogErrorAsync($"Failed to aggregate data: {data} for bucket size {bucketSize}", cancellationToken);
            throw new OperationFailedException($"Failed to aggregate metric data", innerException);
        }

        public async Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            Exception innerException;
            try
            {
                var results = new List<DataPoint>();
                for (var iterDate = from.Date; iterDate <= to.Date; iterDate = iterDate.AddDays(1))
                {
                    var aggregators = await QuerySegmentFile(@namespace, topic, bucketSize, from, to, iterDate, cancellationToken);
                    foreach (var aggregator in aggregators)
                    {
                        (var topicId, var instance, var type) = await metricDefinitionCache.GetValue(aggregator.MetricDefinitionId, cancellationToken);
                        var dataPoint = aggregator.ToDataPoint(@namespace, topic, instance, type);

                        results.Add(dataPoint);
                    }
                }

                return results;
            }
            catch (ObjectDisposedException ex)
            {
                await logger.LogErrorAsync($"[Query] {ex.ObjectName} was used after being disposed. Retry should help", ex, cancellationToken);
                await logger.LogErrorAsync($"[Aggregate] Unexpected excetpion", ex, cancellationToken);
                innerException = ex;
            }
            catch (DataCorruptionException ex)
            {
                await logger.LogErrorAsync($"Possible data corruption in segment file.", ex, cancellationToken);
                await logger.LogErrorAsync($"[Aggregate] Unexpected excetpion", ex, cancellationToken);
                innerException = ex;
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"[Query] Unexpected excetpion", ex, cancellationToken);
                await logger.LogErrorAsync($"[Aggregate] Unexpected excetpion", ex, cancellationToken);
                innerException = ex;
            }

            await logger.LogErrorAsync($"Failed to query data: {(@namespace, topic, from, to, bucketSize)}", cancellationToken);
            throw new OperationFailedException($"Failed to query metric data", innerException);
        }

        private async Task<IEnumerable<MetricBucketBuffer>> QuerySegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime from, DateTime to, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            IMetricReader? reader = null;
            try
            {
                var optionalReader = await segmentFileAccessCache.TryGetReader(@namespace, topic, bucketSize, segmentFileDate, cancellationToken);
                if (optionalReader.IsEmpty)
                {
                    return Enumerable.Empty<MetricBucketBuffer>();
                }

                reader = optionalReader.Value;

                var dataPoints = await reader.GetBuckets(from, to, cancellationToken);

                return dataPoints;
            }
            finally
            {
                reader?.Dispose();
            }
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref segmentFileAccessCache, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
