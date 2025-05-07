using Common.Primitives.Log;
using System.Collections.Concurrent;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class SegmentFileAccessCache
    {
        private readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);
        private readonly SegmentFileFactory segmentFileFactory;
        private readonly ILogger logger;
        private readonly ConcurrentDictionary<SegmentFileKey, CacheEntry<SegmentFileWriter>> cache = new();

        // TODO: Add a timer that evicts writers that are for a previous day
        public SegmentFileAccessCache(SegmentFileFactory segmentFileFactory, ILogger logger)
        {
            this.segmentFileFactory = segmentFileFactory;
            this.logger = logger;
        }

        internal SegmentFileWriter GetOrCreateWriter(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            var key = new SegmentFileKey(@namespace, topic, bucketSize);
            var entry = cache.GetOrAdd(key, k => 
            {
                var file = segmentFileFactory.GetOrCreateSegmentFile(key.Namespace, key.Topic, key.BucketSize, segmentFileDate);
                var writer = file.ClaimWriter();
                return new CacheEntry<SegmentFileWriter>(writer, segmentFileDate, TIME_TO_LIVE);
            });

            entry.Touch();
            return entry.Item;
        }

        internal (bool Exists, SegmentFileReader? Reader) TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            (var exists, var file) = segmentFileFactory.TryGetSegmentFile(@namespace, topic, bucketSize, segmentFileDate);
            if (!exists || file is null)
            {
                return (false, null);
            }

            try
            {
                var reader = file.ClaimReader();
                return (true, reader);
            }
            catch(Exception ex)
            {
                logger.LogError($"Error while trying to claim a reader for {file.FilePath}", ex);
            }

            return (false, null);
        }
    }
}
