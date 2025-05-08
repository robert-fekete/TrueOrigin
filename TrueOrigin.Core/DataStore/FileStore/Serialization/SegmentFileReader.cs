using Common.Primitives.Log;
using System.Buffers.Binary;
using System.IO.MemoryMappedFiles;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileReader : IDisposable
    {
        private const int NO_ITEM_FOUND_POSITION = -1;
        private const int BATCH_SIZE = 50;

        private readonly SegmentFileSynchronizationContext synchronizationContext;
        private readonly MemoryMappedFile memoryMappedFile;
        private readonly MemoryMappedViewAccessor accessor;
        private readonly SafeMemoryMappedFileReader reader;
        private readonly ISegmentFileHeader header;
        private readonly string filePath;
        private readonly ILogger logger;

        private bool isDisposed = false;

        public SegmentFileReader(SegmentFileSynchronizationContext synchronizationContext,
                                 MemoryMappedFile memoryMappedFile,
                                 ISegmentFileHeader header,
                                 string filePath,
                                 ILogger logger)
        {
            this.synchronizationContext = synchronizationContext;
            this.memoryMappedFile = memoryMappedFile;
            this.header = header;
            this.filePath = filePath;
            this.logger = logger;

            logger.LogDebug($"Reader: Opening mmf from {filePath}");

            /// Note: Creating the accessor is messed up. 
            /// 1. Even though we only Read we need ReadWrite File access as the underlying stream is ReadWrite
            /// 2. Even though we only want to read a subsequence, we need to map the whole file (offset=0, size=0).
            /// It's safer to load the whole file (rounded to file pages) to avoid UnauthorizedException. 
            /// See more details in MemoryMappedFileDoc.md
            accessor = memoryMappedFile.CreateViewAccessor(0, 0, MemoryMappedFileAccess.ReadWrite); 
            var bufferSize = BATCH_SIZE * header.RecordSize;
            var length = header.LastBucketOffset - header.HeaderSize;
            reader = new SafeMemoryMappedFileReader(accessor, header.HeaderSize, length, bufferSize, filePath);
        }

        // TODO implement paging
        public async Task<IReadOnlyCollection<MetricAggregatorBufferV1>> GetDataPoints(DateTime from, DateTime to, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            var offset = FindStartOffset(from);
            if (offset == NO_ITEM_FOUND_POSITION)
            {
                await logger.LogDebugAsync($"Reached the end of the written records, time range not found. File: {filePath}", cancellationToken);
                return new MetricAggregatorBufferV1[0];
            }

            var results = GetResults(offset, to);
            return results;
        }

        private int FindStartOffset(DateTime from)
        {
            var result = new List<MetricAggregatorBufferV1>();

            var lastOffset = reader.BatchedRead(0, header.RecordSize, b => IsBucketStartAfterTimestamp(b, from));
            return lastOffset;
        }

        private IReadOnlyCollection<MetricAggregatorBufferV1> GetResults(int startOffset, DateTime to)
        {
            var result = new List<MetricAggregatorBufferV1>();

            var callbackCallNumber = 0;
            var lastOffset = reader.BatchedRead(startOffset, header.RecordSize, b =>
            {
                callbackCallNumber++;
                var agg = new MetricAggregatorBufferV1();
                agg.Deserialize(b.Span);

                if (agg.BucketStartTimestamp > to)
                {
                    return true;
                }

                result.Add(agg);
                return false;
            });

            logger.LogDebug($"Reader read the file til {lastOffset} offset");
            logger.LogDebug($"Reader callback was called {callbackCallNumber} times.");
            return result;
        }

        private bool IsBucketStartAfterTimestamp(ReadOnlyMemory<byte> buffer, DateTime referenceTimestamp)
        {
            var ticks = BinaryPrimitives.ReadInt64BigEndian(buffer.Slice(0, 8).Span);
            var bucketStart = new DateTime(ticks, DateTimeKind.Utc);

            return bucketStart >= referenceTimestamp;
        }

        public void Release(bool disposeSegmentFile)
        {
            Dispose(disposeSegmentFile);
        }

        public void Dispose()
        {
            Dispose(true);
        }

        public void Dispose(bool disposeSegmentFile)
        {
            if (isDisposed)
            {
                return;
            }

            accessor?.Dispose();
            memoryMappedFile?.Dispose();
            synchronizationContext?.ReleaseReader(disposeSegmentFile);

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
