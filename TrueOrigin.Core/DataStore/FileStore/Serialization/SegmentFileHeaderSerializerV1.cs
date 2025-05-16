using Common.Primitives.Log;
using System.Buffers.Binary;
using System.IO.MemoryMappedFiles;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileHeaderSerializerV1 : IDisposable
    {
        public static readonly byte[] HEADER_TERMINATOR = new byte[] { 0xC0, 0xFF, 0xEE, 0xB0, 0x0B, 0x1E };

        private const int IS_COMMITTED_OFFSET = 1;
        private const int IS_SEALED_OFFSET = 2;
        private const int LAST_BUCKET_OFFSET = 8;
        private const int NUMBER_OF_RECORDS_OFFSET  = 20;

        private readonly string filePath;
        private readonly ILogger logger;
        private readonly byte[] buffer;

        private MemoryMappedViewAccessor accessor;
        private MemoryMappedFile memoryMappedFile;
        private SegmentFileHeaderV1? header;
        private volatile bool isDisposed = false;

        public SegmentFileHeaderSerializerV1(MemoryMappedFile memoryMappedFile, string filePath, ILogger logger)
        {
            this.memoryMappedFile = memoryMappedFile;
            this.filePath = filePath;
            this.logger = logger;
            buffer = new byte[GetHeaderSize()];

            logger.LogDebug($"Opening mmf from {0} to {GetHeaderSize()} [{filePath}]");
            accessor = memoryMappedFile.CreateViewAccessor(0, GetHeaderSize(), MemoryMappedFileAccess.ReadWrite);
        }

        public void IncrementNumberOfRecordsInLastBucket(int increment)
        {
            byte isCommitted = 0; // IsCommitted = false
            accessor.Write(IS_COMMITTED_OFFSET, isCommitted);
            try
            {
                var newNumberOfRecords = header.NumberOfRecordsInLastBucket + increment;

                BinaryPrimitives.WriteInt32BigEndian(buffer, newNumberOfRecords);
                accessor.WriteArray(NUMBER_OF_RECORDS_OFFSET, buffer, 0, 4);
            }
            finally
            {
                isCommitted = 1; // IsCommitted = true
                accessor.Write(IS_COMMITTED_OFFSET, isCommitted);
                accessor.Flush();
            }

            LoadHeader();
        }

        public void SealFile()
        {
            var nextDate = GetHeader().LastBucketStart.Date.AddDays(1);
            var endOfFile = GetHeader().EndOfData;
            accessor.Write(IS_SEALED_OFFSET, 1);
            UpdateLastBucket(nextDate, endOfFile, 0);
        }

        public void UpdateLastBucket(DateTime lastBucketStart, int lastBucketOffset, int numberOfBucketsInLastBucket)
        {
            byte isCommitted = 0; // IsCommitted = false
            accessor.Write(IS_COMMITTED_OFFSET, isCommitted);
            try
            {
                // TODO: It'd be nice if this used the SegmentFileHeaderV1 class - we are having header
                // serialization in two places now
                BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(0, 8), lastBucketStart.Ticks);
                BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(8, 4), lastBucketOffset);
                BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(12, 4), numberOfBucketsInLastBucket);
                accessor.WriteArray(LAST_BUCKET_OFFSET, buffer, 0, 16);
            }
            finally
            {
                isCommitted = 1; // IsCommitted = true
                accessor.Write(IS_COMMITTED_OFFSET, isCommitted);
                accessor.Flush();
            }

            LoadHeader();
        }

        public ISegmentFileHeader GetHeader()
        {
            if (Volatile.Read(ref header) is null)
            {
                throw new InvalidOperationException($"Header needs to be loaded before the object is ready");
            }

            return Volatile.Read(ref header)!;
        }

        public static byte[] GenerateEmptyHeader()
        {
            var size = GetHeaderSize();
            var buffer = new byte[size];
            var header = new SegmentFileHeaderV1();
            header.Serialize(buffer);
            Array.Copy(HEADER_TERMINATOR, 0, buffer, header.Size, HEADER_TERMINATOR.Length);

            return buffer;
        }

        private static int GetHeaderSize()
        {
            return SegmentFileHeaderV1.HEADER_SIZE;
        }

        public void LoadHeader()
        {
            accessor.ReadArray(0, buffer, 0, buffer.Length);
            var version = buffer[0];
            var isCommitted = buffer[1];

            if (isCommitted == 0)
            {
                logger.LogWarning($"Header is not committed. Trying to use old one");
                if (Volatile.Read(ref header) is null)
                {
                    logger.LogError($"Previous header is null. The segment file must be corrupted");
                    // TODO Load the segment file and re-calculate the header. Since the previous header is null
                    // no other threads are using the file yet, should be easy to fix it, although probably costly 
                    // Note: This code is currently not executed as the file is validated when created.
                    // Add correction code somewhere else
                    //throw new DataCorruptionException("Segment file", "Header", filePath, "Header is not committed when opening the file.");
                }
            }
            var newHeader = new SegmentFileHeaderV1();
            newHeader.Deserialize(buffer);
            Interlocked.Exchange(ref header, newHeader);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref accessor, null!)?.Dispose();
            Interlocked.Exchange(ref memoryMappedFile, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
