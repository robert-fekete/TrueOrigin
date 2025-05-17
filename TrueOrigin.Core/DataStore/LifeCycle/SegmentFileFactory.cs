using Common.Primitives.Log;
using System.IO;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.PathResolution;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.DataStore.Validation;
using TrueOrigin.Core.ObjectPool;

namespace TrueOrigin.Core.DataStore.LifeCycle
{
    internal class SegmentFileFactory : ISegmentFileFactory
    {
        private static readonly string FILE_NAME_FORMAT = "{0:yyyyMMdd}.bin";
        private readonly SegmentFilePathResolver pathResolver;
        private readonly IObjectPool<MetricBucketBuffer> bucketPool;
        private readonly ILogger logger;
        private readonly byte[] emptyHeader;

        public SegmentFileFactory(SegmentFilePathResolver pathResolver, IObjectPool<MetricBucketBuffer> bucketPool, ILogger logger)
        {
            this.pathResolver = pathResolver;
            this.bucketPool = bucketPool;
            this.logger = logger;

            emptyHeader = SegmentFileHeaderSerializerV1.GenerateEmptyHeader();
        }

        public async Task<SegmentFile> Create(SegmentFileKey key, CancellationToken cancellationToken)
        {
            var fileName = string.Format(FILE_NAME_FORMAT, key.SegmentFileDate);
            string folderPath = await pathResolver.GetFolderPath(key.Namespace, key.Topic, key.BucketSize, cancellationToken);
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

        public async Task<bool> Exists(SegmentFileKey key, CancellationToken cancellation)
        {
            var fileName = string.Format(FILE_NAME_FORMAT, key.SegmentFileDate);
            var folderPath = await pathResolver.GetFolderPath(key.Namespace, key.Topic, key.BucketSize, cancellation);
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
    }
}
