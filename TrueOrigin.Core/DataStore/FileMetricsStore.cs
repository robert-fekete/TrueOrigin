using Common.Core.Utils;
using Common.Primitives.Log;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.Core.DataStore.LifeCycle;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.Exceptions;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.Core.Query;

namespace TrueOrigin.Core.DataStore
{
    internal class FileMetricsStore : IMetricsStore
    {
        private readonly TopicCache topicCache;
        private readonly DimensionsCache dimensionsCache;
        private readonly ISegmentFileSealer fileSealer;
        private readonly BucketStartTimeConverter timeConverter;
        private readonly ILogger logger;

        private ISegmentFileAccessCache segmentFileAccessCache;

        private volatile bool isDisposed = false;

        public FileMetricsStore(TopicCache topicCache,
                                DimensionsCache dimensionsCache,
                                ISegmentFileAccessCache segmentFileAccessCache,
                                ISegmentFileSealer fileSealer,
                                BucketStartTimeConverter timeConverter,
                                ILogger logger)
        {
            this.topicCache = topicCache;
            this.dimensionsCache = dimensionsCache;
            this.segmentFileAccessCache = segmentFileAccessCache;
            this.fileSealer = fileSealer;
            this.timeConverter = timeConverter;
            this.logger = logger;
        }

        public async Task Aggregate(IMetricData data, BucketSize bucketSize, CancellationToken cancellationToken)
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
                    var dimensionsId = await dimensionsCache.GetId(topicId, data.Dimensions, cancellationToken);
                    var bucketStart = timeConverter.CalculateBucketStart(data.Timestamp, bucketSize);

                    await aggregator.Aggregate(bucketStart, dimensionsId, data.Value, cancellationToken);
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
                await logger.LogErrorAsync($"[Aggregate] Possible data corruption in segment file.", ex, cancellationToken);
                innerException = ex;
            }
            catch (OperationCanceledException ex)
            {
                await logger.LogErrorAsync($"[Aggregate] Operation was cancelled.", ex, cancellationToken);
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
            (var startDate, var startIndex) = pagingToken.Map(t => (t.Date, t.Offset)).OrElse((from.Date, 0));
            var adjustedFrom = timeConverter.CalculateBucketStart(from, bucketSize);
            var adjustedTo = timeConverter.CalculateBucketStart(to, bucketSize);

            Exception innerException;
            try
            {
                Optional<PagingToken> nextPagingToken = Optional.Empty<PagingToken>();
                var results = new List<DataPoint>();
                for (var iterDate = startDate; iterDate <= to.Date; iterDate = iterDate.AddDays(1))
                {
                    (var aggregators, nextPagingToken) = await QuerySegmentFile(@namespace,
                                                                                topic,
                                                                                bucketSize,
                                                                                adjustedFrom,
                                                                                adjustedTo,
                                                                                iterDate,
                                                                                startIndex,
                                                                                pageSize - results.Count,
                                                                                cancellationToken);
                    foreach(var aggregator in aggregators) 
                    {
                        await logger.LogDebugAsync($"Fetching dimension for {aggregator.DimensionsId}", cancellationToken);
                        (var topicId, var dimensions) = await dimensionsCache.GetValue(aggregator.DimensionsId, cancellationToken);
                        var dataPoint = aggregator.ToDataPoint(@namespace, topic, dimensions, timeConverter.GetAveragingUnit(bucketSize));

                        results.Add(dataPoint);
                    }

                    if (results.Count == pageSize)
                    {
                        return new QueryResult(results, nextPagingToken);
                    }

                    startIndex = 0; // Reset the startIndex, so the subsequent files are read from the start
                }

                return new QueryResult(results, Optional.Empty<PagingToken>());
            }
            catch (ObjectDisposedException ex)
            {
                await logger.LogErrorAsync($"[Query] {ex.ObjectName} was used after being disposed. Retry should help", ex, cancellationToken);
                innerException = ex;
            }
            catch (DataCorruptionException ex)
            {
                await logger.LogErrorAsync($"[Query] Possible data corruption in segment file.", ex, cancellationToken);
                innerException = ex;
            }
            catch (OperationCanceledException ex)
            {
                await logger.LogErrorAsync($"[Query] Operation was cancelled.", ex, cancellationToken);
                innerException = ex;
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"[Query] Unexpected exception", ex, cancellationToken);
                innerException = ex;
            }

            await logger.LogErrorAsync($"Failed to query data: {(@namespace, topic, from, to, bucketSize)}", cancellationToken);
            throw new OperationFailedException($"Failed to query metric data", innerException);
        }

        private async Task<(IReadOnlyList<MetricBucketBuffer>, Optional<PagingToken>)> QuerySegmentFile(string @namespace,
                                                                                              string topic,
                                                                                              BucketSize bucketSize,
                                                                                              DateTime from,
                                                                                              DateTime to,
                                                                                              DateTime segmentFileDate,
                                                                                              int startIndex,
                                                                                              int pageSize,
                                                                                              CancellationToken cancellationToken)
        {
            IMetricReader? reader = null;
            try
            {
                var optionalReader = await segmentFileAccessCache.TryGetReader(@namespace, topic, bucketSize, segmentFileDate, cancellationToken);
                if (optionalReader.IsEmpty)
                {
                    return (new MetricBucketBuffer[0], Optional.Of(new PagingToken(segmentFileDate.AddDays(1), 0)));
                }

                reader = optionalReader.Value;

                (var dataPoints, var endIndex) = await reader.GetBuckets(from, to, startIndex, pageSize, cancellationToken);
                if (reader.IsDone(endIndex))
                {
                    var nextDate = segmentFileDate.AddDays(1);
                    if (nextDate > to.Date)
                    {
                        return (dataPoints, Optional.Empty<PagingToken>());
                    }
                    return (dataPoints, Optional.Of(new PagingToken(nextDate, 0)));
                }
                else
                {
                    return (dataPoints, Optional.Of(new PagingToken(segmentFileDate, endIndex)));
                }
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
