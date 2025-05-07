using Common.Primitives.Log;
using System.Collections.Concurrent;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class SegmentFileFactory : ISegmentFileDebugViewFactory
    {
        private readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);

        private static readonly string FILE_NAME_FORMAT = "{0:yyyyMMdd}.bin";
        private readonly MetricsStoreConfiguration config;
        private readonly ILogger logger;
        private readonly byte[] emptyHeader;
        private readonly ConcurrentDictionary<SegmentFileKey, CacheEntry<SegmentFile>> cache = new();

        // TODO: Add a timer to evict segment files on next day
        public SegmentFileFactory(MetricsStoreConfiguration config, ILogger logger)
        {
            this.config = config;
            this.logger = logger;

            emptyHeader = SegmentFileHeaderSerializerV1.GenerateEmptyHeader();
        }

        public SegmentFile GetOrCreateSegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            var key = new SegmentFileKey(@namespace, topic, bucketSize);
            if (cache.TryGetValue(key, out var cacheEntry))
            {
                if (cacheEntry.BucketStart == segmentFileDate)
                {
                    return cacheEntry.Item;
                }
                else
                {
                    // TODO Implement full pattern
                    var isDisposed = cacheEntry.Item.StartDisposing();
                }
            }

            var fileName = string.Format(FILE_NAME_FORMAT, segmentFileDate);
            string folderPath = GetFolderPath(@namespace, topic, bucketSize);
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            var filePath = Path.Combine(folderPath, fileName);
            if (!File.Exists(filePath))
            {
                CreateSegmentFile(filePath);
            }

            var entry = cache.AddOrUpdate(key, k =>
            {
                return CreateCacheEntry(filePath, segmentFileDate);
            }, (k, e) =>
            {
                return CreateCacheEntry(filePath, segmentFileDate);
            });

            entry.Touch();
            return entry.Item;
        }

        private CacheEntry<SegmentFile> CreateCacheEntry(string filePath, DateTime segmentFileDate)
        {
            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            logger.LogDebug($"Opening filestream, length {fileStream.Length} [{filePath}]");
            var memoryMappedFile = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, false);
            var headerSerializer = new SegmentFileHeaderSerializerV1(memoryMappedFile, filePath, logger);
            headerSerializer.LoadHeader();
            var segmentFile = new SegmentFile(memoryMappedFile, fileStream, filePath, headerSerializer, logger);

            return new CacheEntry<SegmentFile>(segmentFile, segmentFileDate, TIME_TO_LIVE);
        }

        internal (bool Exists, SegmentFile? segmentFile) TryGetSegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            var fileName = string.Format(FILE_NAME_FORMAT, segmentFileDate);
            var folderPath = GetFolderPath(@namespace, topic, bucketSize);
            var filePath = Path.Combine(folderPath, fileName);

            if (!File.Exists(filePath))
            {
                return (false, null);
            }

            try
            {
                var key = new SegmentFileKey(@namespace, topic, bucketSize);
                var entry = cache.GetOrAdd(key, k =>
                {
                    return CreateCacheEntry(filePath, segmentFileDate);
                });

                entry.Touch();
                return (true, entry.Item);
            }
            catch (IOException ex)
            {
                logger.LogError($"Error while trying to open segment file {filePath} for query.", ex);
                return (false, null);
            }
        }

        ISegmentFileDebugView ISegmentFileDebugViewFactory.GetSegmentFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new InvalidOperationException($"Segment file doesn't exist: {filePath}");
            }

            return new SegmentFile2(filePath, logger);
        }

        private void CreateSegmentFile(string filePath)
        {
            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(emptyHeader, 0, emptyHeader.Length);
            }
        }

        private string GetFolderPath(string @namespace, string topic, BucketSize bucketSize)
        {
            var bucketName = GetBucketName(bucketSize);
            var folderPath = Path.Combine(config.FileStorePath, bucketName, Normalize(@namespace), Normalize(topic));
            return folderPath;
        }

        // TODO: Use TopicID and MetricDefinitionID, this is too slow for the hot path
        // Or at least cache it or store it in the DB
        private string Normalize(string value)
        {
            var normalized = value.Replace(' ', '_');
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                if (normalized.Contains(c))
                {
                    normalized = normalized.Replace(c, '_');
                }
            }
            foreach (var c in Path.GetInvalidPathChars())
            {
                if (normalized.Contains(c))
                {
                    normalized = normalized.Replace(c, '_');
                }
            }

            return normalized;
        }

        private string GetBucketName(BucketSize bucketSize)
        {
            switch (bucketSize)
            {
                case BucketSize.Size1m: return "bucket_1m";
                case BucketSize.Size5m: return "bucket_5m";
                case BucketSize.Size1h: return "bucket_1h";
                case BucketSize.Size12h: return "bucket_12h";
                case BucketSize.Size1d: return "bucket_1d";
                default: throw new InvalidOperationException($"Unsupported bucket size: {bucketSize}");
            }
        }
    }
}
