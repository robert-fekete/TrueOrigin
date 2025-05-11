using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class MetricAggregator : IInitializable, IDisposable
    {
        private readonly SegmentFileStreamWriter writer;
        private readonly List<(MetricAggregatorBufferV1 Agg, long Position)> aggregators = new();
        private readonly ReferenceCounted<SegmentFile>.Lease lease;
        private readonly ILogger logger;

        private bool isDisposed = false;
        private bool isInitialized = false;

        public MetricAggregator(ReferenceCounted<SegmentFile>.Lease lease,
                                SegmentFileStreamWriter writer,
                                ILogger logger)
        {
            this.lease = lease;
            this.writer = writer;
            this.logger = logger;
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            if (isInitialized)
            {
                return;
            }
            aggregators.AddRange(await writer.LoadAggregators(cancellationToken));
            isInitialized = true;
        }

        public async Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            if (!aggregators.Any())
            {
                await writer.CreateNewBucket(bucketStart, cancellationToken);
            }
            else
            {
                var currentBucketStart = aggregators.First().Agg.BucketStartTimestamp;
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
                    aggregators.Clear();
                    await writer.CreateNewBucket(bucketStart, cancellationToken);
                }
            }


            (var aggregator, var position) = await GetOrCreateAggregator(bucketStart, metricDefinitionId, cancellationToken);
            aggregator.Aggregate(value);

            await writer.WriteAggregator(aggregator, position, cancellationToken);
        }

        public async Task Seal(CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            await writer.Seal(cancellationToken);
        }

        private async Task<(MetricAggregatorBufferV1, long)> GetOrCreateAggregator(DateTime bucketStart, long metricDefinitionId, CancellationToken cancellationToken)
        {
            foreach (var entry in aggregators)
            {
                if (entry.Agg.MetricDefinitionId == metricDefinitionId)
                {
                    return entry;
                }
            }

            var newAggregator = new MetricAggregatorBufferV1();
            newAggregator.Reset(bucketStart, metricDefinitionId);
            var newPosition = await writer.AppendAggregator(newAggregator, cancellationToken);

            aggregators.Add((newAggregator, newPosition));

            return (newAggregator, newPosition);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            lease.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
