using Common.Core.Utils;
using Common.Primitives.Log;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.Core.DataStore.LifeCycle;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.Exceptions;

namespace TrueOrigin.Core.DataStore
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

        public async Task<QueryResult> Query(string @namespace,
                                                        string topic,
                                                        DateTime from,
                                                        DateTime to,
                                                        BucketSize bucketSize,
                                                        Optional<PagingToken> pagingToken,
                                                        int pageSize,
                                                        CancellationToken cancellationToken)
        {
            (var startDate, var startOffset) = pagingToken.Map(t => (t.Date, t.Offset)).OrElse((from.Date, 0));
            var adjustedFrom = timeConverter.CalculateBucketStart(from, bucketSize);
            var adjustedTo = timeConverter.CalculateBucketStart(to, bucketSize);

            Exception innerException;
            try
            {
                var results = new List<DataPoint>();
                for (var iterDate = startDate; iterDate <= to.Date; iterDate = iterDate.AddDays(1))
                {
                    var aggregators = await QuerySegmentFile(@namespace, topic, bucketSize, adjustedFrom, adjustedTo, iterDate, cancellationToken);
                    for(int i = startOffset; i < aggregators.Count; i++)
                    {
                        var aggregator = aggregators[i];

                        (var topicId, var instance, var type) = await metricDefinitionCache.GetValue(aggregator.MetricDefinitionId, cancellationToken);
                        var dataPoint = aggregator.ToDataPoint(@namespace, topic, instance, type);

                        results.Add(dataPoint);

                        if (results.Count == pageSize)
                        {
                            return new QueryResult(results, new PagingToken(iterDate, i + 1));
                        }
                    }

                    startOffset = 0; // Reset the startOffset, so the subsequent files are read from the start
                }

                return new QueryResult(results, null);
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

        private async Task<IReadOnlyList<MetricBucketBuffer>> QuerySegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime from, DateTime to, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            IMetricReader? reader = null;
            try
            {
                var optionalReader = await segmentFileAccessCache.TryGetReader(@namespace, topic, bucketSize, segmentFileDate, cancellationToken);
                if (optionalReader.IsEmpty)
                {
                    return new MetricBucketBuffer[0];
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
