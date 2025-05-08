using Common.Primitives.Log;
using System.Collections.Concurrent;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;
using TrueOrigin.Core.DataStore.FileStore.Validation;
using TrueOrigin.Core.Exceptions;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class SegmentFileFactory
    {
        private readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);

        private static readonly string FILE_NAME_FORMAT = "{0:yyyyMMdd}.bin";
        private readonly MetricsStoreConfiguration config;
        private readonly SegmentFileValidator validator;
        private readonly ILogger logger;
        private readonly byte[] emptyHeader;
        private readonly ConcurrentDictionary<SegmentFileKey, CacheEntry<SegmentFile>> cache = new();

        public SegmentFileFactory(MetricsStoreConfiguration config, SegmentFileValidator validator, ILogger logger)
        {
            this.config = config;
            this.validator = validator;
            this.logger = logger;

            emptyHeader = SegmentFileHeaderSerializerV1.GenerateEmptyHeader();
        }

        public SegmentFile GetOrCreateSegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);

            (var isValid, var segmentFile) = GetCacheEntry(key);

            if (isValid && segmentFile is not null)
            {
                return segmentFile;
            }

            logger.LogDebug($"Retrying GetOrCreateSegmentFile call for {key}");

            return GetOrCreateSegmentFile(@namespace, topic, bucketSize, segmentFileDate);
        }

        public (bool Exists, SegmentFile? segmentFile) TryGetSegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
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
                var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);

                (var isValid, var segmentFile) = GetCacheEntry(key);

                if (isValid && segmentFile is not null)
                {
                    return (true, segmentFile);
                }

                logger.LogDebug($"Retrying TryGetSegmentFile call for {key}");

                return TryGetSegmentFile(@namespace, topic, bucketSize, segmentFileDate);
            }
            catch (IOException ex)
            {
                logger.LogError($"Error while trying to open segment file {filePath} for query.", ex);
                return (false, null);
            }
        }

        private (bool IsValid, SegmentFile? segmentFile) GetCacheEntry(SegmentFileKey key)
        {
            var entry = cache.GetOrAdd(key, CreateCacheEntry);
            if (!entry.Item.IsDisposed)
            {
                logger.LogDebug($"Returning segment file from cache for {key}");
                entry.Touch();
                return (true, entry.Item);
            }

            logger.LogWarning($"Segment file for {key} was disposed. Removing from cache and re-creating.");
            if (!cache.TryRemove(key, out var oldEntry))
            {
                logger.LogWarning($"Couldn't evict segment file cache entry for {key}");
            }
            else
            {
                logger.LogDebug($"Evicted segment file cache entry for {key}");
            }

            return (false, null);
        }

        private CacheEntry<SegmentFile> CreateCacheEntry(SegmentFileKey key)
        {
            var fileName = string.Format(FILE_NAME_FORMAT, key.SegmentFileDate);
            string folderPath = GetFolderPath(key.Namespace, key.Topic, key.BucketSize);
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            var filePath = Path.Combine(folderPath, fileName);
            if (!File.Exists(filePath))
            {
                CreateSegmentFileOnDisk(filePath);
            }

            var segmentFile = GetSegmentFileObject(filePath, key.SegmentFileDate);
            return new CacheEntry<SegmentFile>(segmentFile, TIME_TO_LIVE);
        }

        private SegmentFile GetSegmentFileObject(string filePath, DateTime fileDate)
        {
            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            logger.LogDebug($"Opening filestream, length {fileStream.Length} [{filePath}]");
            var headerMmf = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, false);
            var headerSerializer = new SegmentFileHeaderSerializerV1(headerMmf, filePath, logger);
            headerSerializer.LoadHeader();
            var segmentFile = new SegmentFile(headerSerializer, fileStream, fileDate, filePath, logger);

            var result = validator.Validate(segmentFile);
            if (!result.IsValid && result.Reason is not null)
            {
                throw new DataCorruptionException("Segment file", result.Name, filePath, result.Reason);
            }

            return segmentFile;
        }

        private void CreateSegmentFileOnDisk(string filePath)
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
