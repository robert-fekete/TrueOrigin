using Common.Primitives.Log;
using TrueOrigin.Core.Configuration;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class SegmentFileFactory : ISegmentFileDebugViewFactory
    {
        private static readonly string FILE_NAME_FORMAT = "{0:yyyyMMdd}.bin";
        private readonly MetricsStoreConfiguration config;
        private readonly ILogger logger;

        public SegmentFileFactory(MetricsStoreConfiguration config, ILogger logger)
        {
            this.config = config;
            this.logger = logger;
        }

        public SegmentFile GetOrCreateSegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate)
        {
            var fileName = string.Format(FILE_NAME_FORMAT, segmentFileDate);
            string folderPath = GetFolderPath(@namespace, topic, bucketSize);
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            var filePath = Path.Combine(folderPath, fileName);
            if (!File.Exists(filePath))
            {
                CreateSegmentFile(filePath, bucketSize);
            }

            return new SegmentFile(filePath, logger);
        }

        internal (bool Exists, SegmentFile? segmentFile) TryGetSegmentFile(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            var fileName = string.Format(FILE_NAME_FORMAT, segmentFileDate);
            var folderPath = GetFolderPath(@namespace, topic, bucketSize);
            var filePath = Path.Combine(folderPath, fileName);

            if (!File.Exists(filePath))
            {
                return (false, null);
            }

            return (true, new SegmentFile(filePath, logger));
        }

        ISegmentFileDebugView ISegmentFileDebugViewFactory.GetSegmentFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new InvalidOperationException($"Segment file doesn't exist: {filePath}");
            }

            return new SegmentFile(filePath, logger);
        }

        private void CreateSegmentFile(string filePath, BucketSize bucketSize)
        {
            var entries = GetNumberOfEntries(bucketSize);
            var space = entries * MetricAggregatorBuffer.TOTAL_SIZE;
            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.SetLength(space);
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

        // TODO This is incorrect. This assums a single metric definition per file
        private int GetNumberOfEntries(BucketSize bucketSize)
        {
            switch (bucketSize)
            {
                case BucketSize.Size1m: return 24 * 60;
                case BucketSize.Size5m: return 24 * 60 / 5;
                case BucketSize.Size1h: return 24;
                case BucketSize.Size12h: return 24 / 12;
                case BucketSize.Size1d: return 1;
                default: throw new InvalidOperationException($"Unsupported bucket size: {bucketSize}");
            }
        }
    }
}
