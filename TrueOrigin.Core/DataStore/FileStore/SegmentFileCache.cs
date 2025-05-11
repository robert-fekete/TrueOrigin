using Common.Core.Utils;
using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class SegmentFileCache : IDisposable
    {
        private static readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);
        private const int MAX_RETRY = 3;

        private readonly ConcurrentCache<SegmentFileKey, SegmentFile> cache;
        private readonly SegmentFileFactory factory;
        private readonly ILogger logger;

        public SegmentFileCache(SegmentFileFactory factory, ILogger logger)
        {
            this.factory = factory;
            this.logger = logger;

            cache = new(TIME_TO_LIVE, factory.Create, logger);
        }

        public async Task<Optional<ReferenceCounted<SegmentFile>.Lease>> TryGetSegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);

            for (int currentRetry = 1; currentRetry <= MAX_RETRY; currentRetry++)
            {
                var optionalLease = await cache.TryGetItem(key, cancellationToken);
                if (optionalLease.IsPresent)
                {
                    return optionalLease;
                }

                await logger.LogDebugAsync($"Segment file for {key} was disposed.", cancellationToken);
                if (currentRetry < MAX_RETRY)
                {
                    await logger.LogDebugAsync($"Retrying cache the {currentRetry + 1}. time", cancellationToken);
                }
            }
            
            return Optional.Empty<ReferenceCounted<SegmentFile>.Lease>();
        }

        public void Dispose()
        {
            cache.MaskAllForDisposal();
        }
    }
}
