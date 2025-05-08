using Common.Primitives.Log;
using System.Collections.Concurrent;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class SegmentFileAccessCache : IDisposable
    {
        private readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);
        private readonly SegmentFileFactory segmentFileFactory;
        private readonly ILogger logger;
        private readonly ConcurrentDictionary<SegmentFileKey, CacheEntry<SegmentFileWriter>> cache = new();

        private bool isDisposed = false;

        // TODO: Add a timer that evicts writers that are for a previous day
        public SegmentFileAccessCache(SegmentFileFactory segmentFileFactory, ILogger logger)
        {
            this.segmentFileFactory = segmentFileFactory;
            this.logger = logger;
        }

        internal SegmentFileWriter GetOrCreateWriter(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);

            CleanupOldWriters(segmentFileDate);

            var entry = cache.GetOrAdd(key, CreateEntry);

            entry.Touch();
            return entry.Item;
        }

        private void CleanupOldWriters(DateTime cutOffDate)
        {
            var oldWriters = cache.Where(k => k.Value.IsExpired() || k.Key.SegmentFileDate < cutOffDate).ToList();
            foreach(var oldWriter in oldWriters)
            {
                if (cache.TryRemove(oldWriter))
                {
                    logger.LogDebug($"Releasing writer for {oldWriter.Key}");
                    oldWriter.Value.Item.Release();
                }
            }
        }

        private CacheEntry<SegmentFileWriter> CreateEntry(SegmentFileKey key)
        {
            logger.LogDebug($"Creating writer for {key}");

            var file = segmentFileFactory.GetOrCreateSegmentFile(key.Namespace, key.Topic, key.BucketSize, key.SegmentFileDate);
            var writer = file.ClaimWriter();

            var nextDate = key.SegmentFileDate.AddDays(1);
            var timeToLive = nextDate - DateTime.UtcNow + TIME_TO_LIVE;
            return new CacheEntry<SegmentFileWriter>(writer, timeToLive);
        }

        // TODO cache this for 15 mins
        internal (bool Exists, SegmentFileReader? Reader) TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            (var exists, var file) = segmentFileFactory.TryGetSegmentFile(@namespace, topic, bucketSize, segmentFileDate);
            if (!exists || file is null)
            {
                return (false, null);
            }

            try
            {
                logger.LogDebug($"Creating reader for {(@namespace, topic, bucketSize, segmentFileDate)}");
                var reader = file.ClaimReader();
                return (true, reader);
            }
            catch(UnauthorizedAccessException ex)
            {
                logger.LogError($"UnauthorizedAccessException while trying to claim a reader for {file.FilePath}", ex);
            }

            return (false, null);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            foreach(var writer in cache.Values)
            {
                writer.Item.Dispose();
            }

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
