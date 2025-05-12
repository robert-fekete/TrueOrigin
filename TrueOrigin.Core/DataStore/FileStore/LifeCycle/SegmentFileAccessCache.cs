using Common.Core.Utils;
using Common.Primitives.Log;
using System.Collections.Concurrent;
using TrueOrigin.Core.DataStore.FileStore.Cache;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal class SegmentFileAccessCache : IDisposable, ISegmentFileAccessCache
    {
        private static readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);
        private readonly TimeSpan timeToLiveOffset;
        private readonly ILogger logger;
        private readonly ConcurrentDictionary<SegmentFileKey, CacheEntry<IMetricAggregator>> cache = new();
        private readonly ISegmentFileAccessFactory accessFactory;
        private bool isDisposed = false;

        // TODO: Add a timer that evicts writers that are for a previous day
        public SegmentFileAccessCache(ISegmentFileAccessFactory accessFactory, ILogger logger)
            : this(accessFactory, TIME_TO_LIVE, logger)
        {
            this.accessFactory = accessFactory;
        }
        public SegmentFileAccessCache(ISegmentFileAccessFactory accessFactory, TimeSpan timeToLive, ILogger logger)
        {
            this.accessFactory = accessFactory;
            this.timeToLiveOffset = timeToLive;
            this.logger = logger;
        }

        public async Task<IMetricAggregator> GetOrCreateWriter(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);

            await SealOldWriters(key, cancellationToken);
            CleanupOldWriters(segmentFileDate);

            var entry = cache.GetOrAdd(key, k => CreateEntryAsync(k, cancellationToken).Result);

            return entry.Item;
        }

        /// <summary>
        /// This is needed so we can seal the last bucket. The last bucket otherwise always stays "active" and
        /// never gets queried. This is not so much of a problem for 1m bucket as we only lose one minute of data, 
        /// but for 12h or 1d we lose quite a lot.
        /// Logic: When we get a data point which requires to write to the next file, we manually finalize the previous 
        /// writer and seal the previous file.
        /// This is not fool proof as if the server processed the minute 23:59 and then restarts before processing the minute 00:00
        /// then the writer is not in memory/cache for the previous day and won't get finalized. The chance for this is very low though.
        /// </summary>
        private async Task SealOldWriters(SegmentFileKey key, CancellationToken cancellationToken)
        {
            var previousWriterKey = cache.Keys.Where(k => k.Namespace == key.Namespace
                                        && k.Topic == key.Topic
                                        && k.BucketSize == key.BucketSize
                                        && k.SegmentFileDate <= key.SegmentFileDate.AddDays(-1)).FirstOrDefault();

            if (previousWriterKey == default)
            {
                return;
            }

            var writer = cache[previousWriterKey];

            await logger.LogDebugAsync($"Sealing segment file for {key}", cancellationToken);
            await writer.Item.Seal(cancellationToken);
        }

        // TODO SealOldWriters and CleanupOldWriters should be merged - if I dispose the writer before I seal it the logic will have an issue
        private void CleanupOldWriters(DateTime cutOffDate)
        {
            var oldWriters = cache.Where(k => k.Value.IsExpired() || k.Key.SegmentFileDate < cutOffDate).ToList();
            foreach (var oldWriter in oldWriters)
            {
                if (cache.TryRemove(oldWriter))
                {
                    logger.LogDebug($"Releasing writer for {oldWriter.Key}");
                    oldWriter.Value.Item.Dispose();
                }
            }
        }

        private async Task<CacheEntry<IMetricAggregator>> CreateEntryAsync(SegmentFileKey key, CancellationToken cancellationToken)
        {
            try
            {
                var aggregator = await accessFactory.CreateAggregator(key, cancellationToken);

                var nextDate = key.SegmentFileDate.AddDays(1);
                var timeToLive = nextDate - DateTime.UtcNow + timeToLiveOffset;
                return new CacheEntry<IMetricAggregator>(aggregator, timeToLive);
            }
            catch
            {
                // TODO retry
                throw;
            }
        }

        // TODO cache this for 15 mins
        // Update: Think about it, do I need this? Segment file is cached and caching the reader for 15 mins would mean the memory mapped file 
        // (and the content we can access) isn't updated for 15 mins. This way we will have at least 15 mins of delay when querying.
        //
        // TODO: This method might not make any sense. Other then creating the SegmentFileKey and the retry, it doesn't do anything
        public async Task<Optional<IMetricReader>> TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            try
            {
                var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);
                var optionalFile = await accessFactory.TryCreateMetricReader(key, cancellationToken);

                return optionalFile;
            }
            catch
            {
                // TODO retry
                throw;
            }
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            foreach (var writer in cache.Values)
            {
                writer.Item.Dispose();
            }
            accessFactory.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
