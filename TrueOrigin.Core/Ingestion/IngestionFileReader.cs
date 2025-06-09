using Common.Primitives.Log;
using System.Buffers.Binary;
using System.IO;
using System.IO.MemoryMappedFiles;

namespace TrueOrigin.Core.Ingestion
{
    internal class IngestionFileReader : IDisposable
    {
        private const int HEADER_SIZE = 8;
        private readonly byte[] sizeBuffer = new byte[4];
        private readonly ILogger logger;

        private int position = HEADER_SIZE;
        private FileStream fileStream;
        private MemoryMappedViewAccessor accessor;
        private MemoryMappedFile memoryMappedFile;
        private volatile bool isDisposed = false;

        public IngestionFileReader(string filePath, ILogger logger)
        {
            fileStream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            logger.LogDebug($"Opening filestream, length {fileStream.Length} [{filePath}]");

            memoryMappedFile = MemoryMappedFile.CreateFromFile(fileStream, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, false);
            accessor = memoryMappedFile.CreateViewAccessor(0, HEADER_SIZE, MemoryMappedFileAccess.ReadWrite);
            this.logger = logger;

            position = accessor.ReadInt32(0);
            if (position != HEADER_SIZE)
            {
                logger.LogInfo($"File {filePath} was partially processed. Starting from {position}");
            }
            fileStream.Seek(position, SeekOrigin.Begin);
        }

        public async Task<(int ReadBytes, bool IsEndReached)> ReadRecord(byte[] buffer, CancellationToken cancellationToken)
        {
            var bytesRead = await fileStream.ReadAsync(sizeBuffer, 0, 4, cancellationToken);
            if (bytesRead == 0)
            {
                return (bytesRead, true);
            }
            else if (bytesRead != 4)
            {
                throw new InvalidOperationException($"{bytesRead} was read instead of 4, something is wrong");
            }

            int size = BinaryPrimitives.ReadInt32BigEndian(sizeBuffer);
            bytesRead = await fileStream.ReadAsync(buffer, 0, size, cancellationToken);
            if (bytesRead == 0)
            {
                return (bytesRead, true);
            }
            else if (bytesRead != size)
            {
                throw new InvalidOperationException($"{bytesRead} was read instead of {size}, something is wrong");
            }

            accessor.Write(0, fileStream.Position);
            accessor.Flush();
            await logger.LogDebugAsync($"Header was updated to position {fileStream.Position}", cancellationToken);

            return (bytesRead, false);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref accessor, null!)?.Dispose();
            Interlocked.Exchange(ref memoryMappedFile, null!)?.Dispose();
            Interlocked.Exchange(ref fileStream, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
