using Common.Primitives.Log;
using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{

    internal class SegmentFile
    {
        private readonly ManualResetEventSlim disposingInProgress = new(true);
        private readonly FileStream fileStream;
        private readonly SegmentFileSynchronizationContext synchronizationContext;
        private readonly SegmentFileHeaderSerializerV1 headerSerializer;
        private readonly ILogger logger;

        private volatile bool isDisposed = false;

        public SegmentFile(FileStream fileStream,
                           string filePath,
                           SegmentFileHeaderSerializerV1 headerSerializer,
                           ILogger logger)
        {
            this.fileStream = fileStream;
            FilePath = filePath;
            this.headerSerializer = headerSerializer;
            this.logger = logger;

            synchronizationContext = new();
        }
        public string FilePath { get; }

        public SegmentFileReader ClaimReader()
        {
            disposingInProgress.Wait();
            if (isDisposed)
            {
                throw new InvalidOperationException($"Segment file is already disposed, can't use it anymore");
            }

            synchronizationContext.ClaimReader();

            var header = headerSerializer.GetHeader();
            logger.LogDebug($"File Stream size when opening reader: {fileStream.Length}");
            var memoryMappedFile = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, true);
            return new SegmentFileReader(synchronizationContext, memoryMappedFile, header, FilePath, logger);
        }

        public SegmentFileWriter ClaimWriter()
        {
            disposingInProgress.Wait();
            if (isDisposed)
            {
                throw new InvalidOperationException($"Segment file is already disposed, can't use it anymore");
            }

            synchronizationContext.ClaimWriter();

            return new SegmentFileWriter(synchronizationContext, fileStream, headerSerializer, FilePath, logger);
        }

        public bool StartDisposing()
        {
            if (isDisposed)
            {
                return true;
            }

            if (synchronizationContext.IsInUse())
            {
                return false;
            }

            disposingInProgress.Reset();
            try
            {
                if (synchronizationContext.IsInUse())
                {
                    return false;
                }

                Dispose();
                return true;
            }
            finally
            {
                disposingInProgress.Set();
            }
        }

        private void Dispose()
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
