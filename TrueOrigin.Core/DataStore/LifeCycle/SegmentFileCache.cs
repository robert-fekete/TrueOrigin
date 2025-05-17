using Common.Core.Utils;
using Common.Primitives.Log;
using TrueOrigin.Core.Cache.Leasing;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.Serialization;

namespace TrueOrigin.Core.DataStore.LifeCycle
{
    internal class SegmentFileCache : IDisposable, ISegmentFileCache
    {
        private static readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);
        private const int MAX_RETRY = 3;

        private readonly ISegmentFileFactory factory;
        private readonly ILogger logger;

        private LeaseCache<SegmentFileKey, SegmentFile> cache;

        public SegmentFileCache(ISegmentFileFactory factory, ILogger logger)
        {
            this.factory = factory;
            this.logger = logger;

            cache = new(TIME_TO_LIVE, factory.Create, logger);
        }

        // TODO: Make this class own the key->path conversion and make the cache key the filepath
        // This way we can fetch segment files through the cache via the file path
        public async Task<Optional<ReferenceCounted<SegmentFile>.Lease>> TryGetSegmentFile(SegmentFileKey key, bool createIfDoesntExist, CancellationToken cancellationToken)
        {
            var doesExist = await factory.Exists(key, cancellationToken);
            if (!createIfDoesntExist && !doesExist)
            {
                return Optional.Empty<ReferenceCounted<SegmentFile>.Lease>();
            }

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
            Interlocked.Exchange(ref cache, null!)?.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}
