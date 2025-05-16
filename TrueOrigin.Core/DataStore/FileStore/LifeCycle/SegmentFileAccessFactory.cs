using Common.Core.Utils;
using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.ObjectPool;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal class SegmentFileAccessFactory : ISegmentFileAccessFactory
    {
        private readonly ILogger logger;

        private ISegmentFileCache segmentFileCache;
        private readonly IObjectPool<MetricBucketBuffer> bucketPool;
        private volatile bool isDisposed = false;

        public SegmentFileAccessFactory(ISegmentFileCache segmentFileCache, IObjectPool<MetricBucketBuffer> bucketPool, ILogger logger)
        {
            this.segmentFileCache = segmentFileCache;
            this.bucketPool = bucketPool;
            this.logger = logger;
        }

        public async Task<IMetricAggregator> CreateAggregator(SegmentFileKey key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating aggregator for {key}", cancellationToken);

            var optionalFile = await segmentFileCache.TryGetSegmentFile(key, true, cancellationToken);
            try
            {
                if (optionalFile.IsEmpty)
                {
                    throw new InvalidOperationException($"Segment file doesn't exist - something must be wrong with the segment file cache");
                }

                //metricsClient.Emit(INSTANCE_NAME, "Aggregator created", aggregator.ToString()!, 1);
                var writer = optionalFile.Value.Value.ClaimWriter();
                var aggregator = new MetricAggregator(optionalFile.Value, bucketPool, writer, logger);

                return aggregator;
            }
            catch
            {
                optionalFile.IfPresent(l => l.Dispose()); // Failed to create the writer, nobody owns the lease anymore
                throw;
            }
        }

        public async Task<Optional<IMetricReader>> TryCreateMetricReader(SegmentFileKey key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating reader for {key}", cancellationToken);
            var optionalFile = await segmentFileCache.TryGetSegmentFile(key, false, cancellationToken);

            try
            {
                return optionalFile.Map<IMetricReader>(lease =>
                {
                    var reader = lease.Value.ClaimReader();
                    return new MetricReader(lease, reader, logger);
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                var filePath = optionalFile.Map(f => f.Value.FilePath).OrElse("N/A");
                await logger.LogErrorAsync($"UnauthorizedAccessException while trying to claim a reader for {filePath}", ex, cancellationToken);

                optionalFile.IfPresent(l => l.Dispose()); // Failed to create the reader, nobody owns the lease anymore
                throw;
            }
            catch
            {
                optionalFile.IfPresent(l => l.Dispose()); // Failed to create the reader, nobody owns the lease anymore
                throw;
            }
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref segmentFileCache, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
