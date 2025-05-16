using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.ObjectPool;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class MetricAggregator : IInitializable, IMetricAggregator
    {
        private readonly SegmentFileStreamWriter writer;
        private readonly List<(MetricBucketBuffer Bucket, long Position)> buckets = new();
        private readonly ILogger logger;

        private ReferenceCounted<SegmentFile>.Lease lease;
        private readonly IObjectPool<MetricBucketBuffer> bucketPool;
        private volatile bool isDisposed = false;
        private bool isInitialized = false;

        public MetricAggregator(ReferenceCounted<SegmentFile>.Lease lease,
                                IObjectPool<MetricBucketBuffer> bucketPool,
                                SegmentFileStreamWriter writer,
                                ILogger logger)
        {
            this.lease = lease;
            this.bucketPool = bucketPool;
            this.writer = writer;
            this.logger = logger;
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            if (isInitialized)
            {
                return;
            }
            buckets.AddRange(await writer.LoadBuckets(cancellationToken));
            isInitialized = true;
        }

        public async Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            if (!buckets.Any())
            {
                await writer.CreateNewBucket(bucketStart, cancellationToken);
            }
            else
            {
                var currentBucketStart = buckets.First().Bucket.BucketStartTimestamp;
                if (currentBucketStart > bucketStart)
                {
                    // An older data point appeared, should not happen...
                    // TODO Fix this? Reorder file? 
                    await logger.LogErrorAsync($"{bucketStart} is before our last bucket: {currentBucketStart}. Skipping for now", cancellationToken);
                    return;
                }

                if (currentBucketStart < bucketStart)
                {
                    // Time to start a new bucket
                    ClearBuckets();
                    await writer.CreateNewBucket(bucketStart, cancellationToken);
                }
            }


            (var bucket, var position) = await GetOrCreateBucket(bucketStart, metricDefinitionId, cancellationToken);
            bucket.Aggregate(value);

            await writer.WriteBucket(bucket, position, cancellationToken);
        }

        public async Task Seal(CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            ClearBuckets();
            await writer.Seal(cancellationToken);
        }

        private async Task<(MetricBucketBuffer, long)> GetOrCreateBucket(DateTime bucketStart, long metricDefinitionId, CancellationToken cancellationToken)
        {
            foreach (var entry in buckets)
            {
                if (entry.Bucket.MetricDefinitionId == metricDefinitionId)
                {
                    return entry;
                }
            }

            var newBucket = bucketPool.Get();
            newBucket.Reset(bucketStart, metricDefinitionId);
            var newPosition = await writer.AppendBucket(newBucket, cancellationToken);

            buckets.Add((newBucket, newPosition));

            return (newBucket, newPosition);
        }

        private void ClearBuckets()
        {
            foreach((var bucket, var _) in buckets)
            {
                bucketPool.Return(bucket);
            }
            buckets.Clear();
        }

        public override string ToString()
        {
            return $"Aggregator: {string.Join("/", writer.FilePath.Split('\\')[^4..])}";
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            //metricsClient.Emit("Disposed", "Metric Aggregator", writer.Item.ToString()!, 1);
            Interlocked.Exchange(ref lease, null!)?.Dispose();
            ClearBuckets();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
