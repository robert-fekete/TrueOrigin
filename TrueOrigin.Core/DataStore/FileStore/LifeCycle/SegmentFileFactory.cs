using Common.Primitives.Log;
using System.IO;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.ObjectPool;
using TrueOrigin.Core.DataStore.FileStore.Serialization;
using TrueOrigin.Core.DataStore.FileStore.Validation;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal class SegmentFileFactory : ISegmentFileFactory
    {
        private static readonly string FILE_NAME_FORMAT = "{0:yyyyMMdd}.bin";
        private readonly MetricsStoreConfiguration config;
        private readonly IObjectPool<MetricBucketBuffer> bucketPool;
        private readonly ILogger logger;
        private readonly byte[] emptyHeader;

        public SegmentFileFactory(MetricsStoreConfiguration config, IObjectPool<MetricBucketBuffer> bucketPool, ILogger logger)
        {
            this.config = config;
            this.bucketPool = bucketPool;
            this.logger = logger;

            emptyHeader = SegmentFileHeaderSerializerV1.GenerateEmptyHeader();
        }

        public async Task<SegmentFile> Create(SegmentFileKey key, CancellationToken cancellationToken)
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
            return segmentFile;
        }

        public SegmentFile GetSegmentFileObject(string filePath, DateTime fileDate)
        {
            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            logger.LogDebug($"Opening filestream, length {fileStream.Length} [{filePath}]");
            var headerMmf = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, false);
            var headerSerializer = new SegmentFileHeaderSerializerV1(headerMmf, filePath, logger);
            var segmentFile = new SegmentFile(headerSerializer, bucketPool, fileStream, fileDate, filePath, logger);

            ValidateSegmentFile(segmentFile, fileDate);

            // This needs to happen after validation as the header might be corrupted and impossible to load
            headerSerializer.LoadHeader();

            return segmentFile;
        }

        public bool Exists(SegmentFileKey key)
        {
            var fileName = string.Format(FILE_NAME_FORMAT, key.SegmentFileDate);
            var folderPath = GetFolderPath(key.Namespace, key.Topic, key.BucketSize);
            var filePath = Path.Combine(folderPath, fileName);

            return File.Exists(filePath);
        }

        private static void ValidateSegmentFile(SegmentFile segmentFile, DateTime segmentFileDate)
        {
            try
            {
                using (var validator = new SegmentFileValidator(segmentFile.ClaimFullReader(), segmentFileDate))
                {
                    validator.Validate();
                }
            }
            catch
            {
                segmentFile?.Dispose();
                throw;
            }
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

        // TODO!: Use TopicID and MetricDefinitionID, this is too slow for the hot path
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
