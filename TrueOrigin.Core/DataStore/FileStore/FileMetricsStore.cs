using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;
using TrueOrigin.Core.Exceptions;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class FileMetricsStore : IMetricsStore, IDisposable
    {
        private readonly TopicCache topicCache;
        private readonly MetricDefinitionCache metricDefinitionCache;
        private readonly ISegmentFileAccessCache segmentFileAccessCache;
        private readonly BucketStartTimeConverter timeConverter;
        private readonly ILogger logger;

        private bool isDisposed = false;

        /// TODO Consistency checks
        /// Iterate through the records and check if header details are correct
        /// Also check if the file is in ordered state
        /// Check if the segment file is "sealed" (last bucket is 00:00 next day and offset is end of file)
        public FileMetricsStore(TopicCache topicCache,
                                MetricDefinitionCache metricDefinitionCache,
                                ISegmentFileAccessCache segmentFileAccessCache,
                                BucketStartTimeConverter timeConverter,
                                ILogger logger)
        {
            this.topicCache = topicCache;
            this.metricDefinitionCache = metricDefinitionCache;
            this.segmentFileAccessCache = segmentFileAccessCache;
            this.timeConverter = timeConverter;
            this.logger = logger;
        }

        public async Task Aggregate(MetricDataBuffer data, BucketSize bucketSize, CancellationToken cancellationToken)
        {
            SegmentFileWriter? writer = null;
            try
            {
                var segmentFileDate = timeConverter.CalculateSegmentFileDate(data.Timestamp);
                writer = await segmentFileAccessCache.GetOrCreateWriter(data.Namespace, data.Topic, bucketSize, segmentFileDate, cancellationToken);
                await writer.InitAsync(cancellationToken);

                var bucketStart = timeConverter.CalculateBucketStart(data.Timestamp, bucketSize);
                var topicId = await topicCache.GetId(data.Namespace, data.Topic, cancellationToken);
                var metricDefinitionId = await metricDefinitionCache.GetId(topicId, data.Instance, data.Type, cancellationToken);

                await writer.Aggregate(bucketStart, metricDefinitionId, data.Value, cancellationToken);
                return;
            }
            catch (ObjectDisposedException ex)
            {
                await logger.LogErrorAsync($"[Aggregate] {ex.ObjectName} was used after being disposed. Retry should help", ex, cancellationToken);
            }
            catch (DataCorruptionException ex)
            {
                await logger.LogErrorAsync($"Possible data corruption in segment file. Reason: {ex.Reason}", ex, cancellationToken);
                writer?.Dispose();
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"[Aggregate] Unexpected excetpion", ex, cancellationToken);
            }

            await logger.LogErrorAsync($"Failed to aggregate data: {data} for bucket size {bucketSize}", cancellationToken);
            throw new OperationFailedException($"Failed to aggregate metric data");
        }

        public async Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken)
        {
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
            }
            catch (DataCorruptionException ex)
            {
                await logger.LogErrorAsync($"Possible data corruption in segment file. Reason: {ex.Reason}", ex, cancellationToken);
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"[Query] Unexpected excetpion", ex, cancellationToken);
            }

            await logger.LogErrorAsync($"Failed to query data: {(@namespace, topic, from, to, bucketSize)}", cancellationToken);
            throw new OperationFailedException($"Failed to query metric data");
        }

        private async Task<IEnumerable<MetricAggregatorBufferV1>> QuerySegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime from, DateTime to, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            SegmentFileReader? reader = null;
            try
            {
                (var exists, reader) = segmentFileAccessCache.TryGetReader(@namespace, topic, bucketSize, segmentFileDate);
                if (!exists || reader is null)
                {
                    return Enumerable.Empty<MetricAggregatorBufferV1>();
                }

                var dataPoints = await reader.GetDataPoints(from, to, cancellationToken);
                reader.Release();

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

            segmentFileAccessCache?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
