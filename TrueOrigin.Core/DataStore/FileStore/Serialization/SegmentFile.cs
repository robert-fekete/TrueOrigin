using Common.Primitives.Log;
using System.IO;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.DataStore.FileStore.Cache;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{

    internal class SegmentFile : IDisposable, IFinalizable
    {
        private const int BATCH_SIZE = 50;

        private readonly DateTime fileDate;
        private readonly ILogger logger;

        private FileStream fileStream;
        private SegmentFileHeaderSerializerV1 headerSerializer;

        private volatile bool isDisposed = false;
        private bool isToBeSealed = false;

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
        }
        public string FilePath { get; }

        public void MarkForSealing()
        {
            isToBeSealed = true;
        }

        // TODO Make these async
        public SegmentFileStreamWriter ClaimWriter()
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            logger.LogInfo($"Creating writer for segment file: {FilePath}");
            return new SegmentFileStreamWriter(fileStream, headerSerializer, FilePath, fileDate, BATCH_SIZE, logger);
        }

        public SegmentFileMmfReader ClaimReader()
        {
            return CreateReader(mmf =>
            { 
                var header = headerSerializer.GetHeader();
                var reader = new SegmentFileMmfReader(mmf, header, fileStream.Length, BATCH_SIZE, FilePath);
                return reader;
            });
        }

        internal SegmentFileMmfReader ClaimFullReader()
        {
            return CreateReader(mmf =>
            {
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
            logger.LogInfo($"Creating full reader for segment file: {FilePath}");
            // TODO: Check if fileStream.Length/header.LastBucketStart has changed and only create a new mmf it it did.
            var memoryMappedFile = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, true);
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
            Interlocked.Exchange(ref fileStream, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }

        public void CleanUp()
        {
            logger.LogInfo($"Cleaning up {FilePath}");
            if (isToBeSealed)
            {
                logger.LogInfo($"The file is marked for sealing. Sealing it.");

                var writer = ClaimWriter();
                writer.Seal();
            }
        }
    }
}
