using Common.Primitives.Log;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.DataStore.FileStore.Validation;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{

    internal class SegmentFile : IDisposable
    {
        private const int BATCH_SIZE = 50;

        private readonly ManualResetEventSlim disposingInProgress = new(true);
        private readonly FileStream fileStream;
        private readonly DateTime fileDate;
        private readonly SegmentFileSynchronizationContext synchronizationContext;
        private readonly SegmentFileHeaderSerializerV1 headerSerializer;
        private readonly ILogger logger;

        private volatile bool isDisposed = false;

        public SegmentFile(SegmentFileHeaderSerializerV1 headerSerializer,
                           FileStream fileStream,
                           DateTime fileDate,
                           string filePath,
                           ILogger logger)
        {
            this.fileStream = fileStream;
            this.fileDate = fileDate;
            FilePath = filePath;
            this.headerSerializer = headerSerializer;
            this.logger = logger;

            synchronizationContext = new(StartDisposing);
        }
        public string FilePath { get; }
        public bool IsDisposed => isDisposed;

        public SegmentFileReader ClaimReader()
        {
            disposingInProgress.Wait();
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            logger.LogDebug($"Claiming reader for segment file: {FilePath}");
            synchronizationContext.ClaimReader();

            var header = headerSerializer.GetHeader();
            logger.LogDebug($"File Stream size when opening reader: {fileStream.Length}");
            var memoryMappedFile = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, true);
            return new SegmentFileReader(synchronizationContext, memoryMappedFile, header, FilePath, logger);
        }

        public SegmentFileStreamWriter ClaimWriter()
        {
            disposingInProgress.Wait();
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            logger.LogDebug($"Claiming writer for segment file: {FilePath}");

            return new SegmentFileStreamWriter(fileStream, headerSerializer, FilePath, fileDate, BATCH_SIZE, logger);
        }

        internal SegmentFileValidator ClaimValidator()
        {
            disposingInProgress.Wait();
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            logger.LogDebug($"Claiming validator for segment file: {FilePath}");
            synchronizationContext.ClaimReader();

            var memoryMappedFile = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, true);
            return new SegmentFileValidator(synchronizationContext, memoryMappedFile, fileStream.Length, FilePath, fileDate);
        }

        public bool StartDisposing()
        {
            if (isDisposed)
            {
                return true;
            }

            logger.LogDebug($"Starting disposing segment file: {FilePath}");
            disposingInProgress.Reset();
            try
            {
                if (synchronizationContext.IsInUse())
                {
                    logger.LogDebug($"Segment file still in use: {FilePath}");
                    return false;
                }

                Dispose();
                logger.LogDebug($"Disposed segment file: {FilePath}");
                return true;
            }
            finally
            {
                disposingInProgress.Set();
            }
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            disposingInProgress?.Dispose();
            synchronizationContext?.Dispose();
            headerSerializer?.Dispose();
            fileStream?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
