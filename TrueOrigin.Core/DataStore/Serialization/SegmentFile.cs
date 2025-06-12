using Common.Primitives.Log;
using System.IO;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.ObjectPool;

namespace TrueOrigin.Core.DataStore.Serialization
{

    internal class SegmentFile : IDisposable
    {
        private const int BATCH_SIZE = 50;

        private readonly DateTime fileDate;
        private readonly ILogger logger;

        private readonly IObjectPool<MetricBucketBuffer> bucketPool;
        private FileStream fileStream;
        private SegmentFileHeaderSerializerV1 headerSerializer;
        private MemoryMappedFile? memoryMappedFile;

        private long previousFileSize;
        private volatile bool isDisposed = false;

        public SegmentFile(SegmentFileHeaderSerializerV1 headerSerializer,
                           IObjectPool<MetricBucketBuffer> bucketPool,
                           FileStream fileStream,
                           DateTime fileDate,
                           string filePath,
                           ILogger logger)
        {
            this.fileStream = fileStream;
            this.fileDate = fileDate;
            FilePath = filePath;
            this.headerSerializer = headerSerializer;
            this.bucketPool = bucketPool;
            this.logger = logger;
        }
        public string FilePath { get; }

        // TODO Make these async
        public SegmentFileStreamWriter ClaimWriter()
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }
            if (headerSerializer.GetHeader().IsSealed)
            {
                logger.LogError($"Opening writer for a sealed file: {FilePath}");
            }

            logger.LogDebug($"Creating writer for segment file: {FilePath}");
            return new SegmentFileStreamWriter(fileStream, headerSerializer, bucketPool, FilePath, fileDate, BATCH_SIZE, logger);
        }

        public SegmentFileMmfReader ClaimReader()
        {
            return CreateReader(mmf =>
            { 
                var header = headerSerializer.GetHeader();
                logger.LogDebug($"Creating header reader for segment file: {FilePath}");
                var reader = new SegmentFileMmfReader(mmf, header, fileStream.Length, BATCH_SIZE, FilePath);
                return reader;
            });
        }

        internal SegmentFileMmfReader ClaimFullReader()
        {
            return CreateReader(mmf =>
            {
                logger.LogDebug($"Creating full reader for segment file: {FilePath}");
                return new SegmentFileMmfReader(mmf, 0, fileStream.Length, BATCH_SIZE, FilePath);
            });
        }

        private SegmentFileMmfReader CreateReader(Func<MemoryMappedFile, SegmentFileMmfReader> createReadercallback)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            logger.LogTrace($"File Stream size when opening reader: {fileStream.Length}");

            // Only map the file again if the length has changed
            if (memoryMappedFile is null || previousFileSize != fileStream.Length)
            {
                memoryMappedFile?.Dispose();
                memoryMappedFile = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, true);
                previousFileSize = fileStream.Length;
            }

            var reader = createReadercallback(memoryMappedFile);

            return reader;
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref headerSerializer, null!)?.Dispose();
            Interlocked.Exchange(ref memoryMappedFile, null!)?.Dispose();
            Interlocked.Exchange(ref fileStream, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
