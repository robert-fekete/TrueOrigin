using Common.Primitives.Log;
using System.Buffers.Binary;
using System.IO.MemoryMappedFiles;
using System.Threading;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileReader : IDisposable
    {
        private const int NO_ITEM_FOUND_POSITION = -1;
        private const int BATCH_SIZE = 50;

        private readonly SegmentFileSynchronizationContext synchronizationContext;
        private readonly MemoryMappedViewAccessor accessor;
        private readonly ISegmentFileHeader header;
        private readonly string filePath;
        private readonly byte[] buffer;
        private readonly ILogger logger;

        private bool isDisposed = false;

        public SegmentFileReader(SegmentFileSynchronizationContext synchronizationContext,
                                 MemoryMappedFile memoryMappedFile,
                                 ISegmentFileHeader header,
                                 string filePath,
                                 ILogger logger)
        {
            this.synchronizationContext = synchronizationContext;
            this.header = header;
            this.filePath = filePath;
            this.logger = logger;

            buffer = new byte[BATCH_SIZE * header.RecordSize];
            var length = header.LastBucketOffset - header.HeaderSize;
            logger.LogDebug($"Opening mmf from {header.HeaderSize} to {length + header.HeaderSize} [{filePath}]");
            accessor = memoryMappedFile.CreateViewAccessor(header.HeaderSize, length, MemoryMappedFileAccess.ReadWrite); // Note: We only need Read, but Windows can't have mixed mode operations
        }

        // TODO implement paging
        public async Task<IReadOnlyCollection<MetricAggregatorBufferV1>> GetDataPoints(DateTime from, DateTime to, CancellationToken cancellationToken)
        {
            var offset = FindStartOffset(from);
            if (offset == NO_ITEM_FOUND_POSITION)
            {
                await logger.LogTraceAsync($"Reached the end of the written records, time range not found. File: {filePath}", cancellationToken);
                return new MetricAggregatorBufferV1[0];
            }

            var results = GetResults(offset, to);
            return results;
        }

        private int FindStartOffset(DateTime from)
        {
            var recordSize = header.RecordSize;
            var offset = 0;

            for (; offset < accessor.Capacity; offset += buffer.Length)
            {
                var readCount = accessor.ReadArray(offset, buffer, 0, buffer.Length);
                var recordCount = readCount / recordSize;
                var lastRecordOffset = (recordCount - 1) * recordSize;
                var lastTicks = BinaryPrimitives.ReadInt64BigEndian(buffer.AsSpan(lastRecordOffset));

                var lastBucketStart = new DateTime(lastTicks, DateTimeKind.Utc);
                if (lastBucketStart < from)
                {
                    continue;
                }

                for(int bufferOffset = 0; bufferOffset < readCount; bufferOffset += recordSize)
                {
                    var ticks = BinaryPrimitives.ReadInt64BigEndian(buffer.AsSpan(bufferOffset, 8));
                    var bucketStart = new DateTime(ticks, DateTimeKind.Utc);
                    if (bucketStart >= from)
                    {
                        return offset + bufferOffset;
                    }
                }
            }

            return NO_ITEM_FOUND_POSITION;
        }

        private IReadOnlyCollection<MetricAggregatorBufferV1> GetResults(int startOffset, DateTime to)
        {
            var recordSize = MetricAggregatorBufferV1.TOTAL_SIZE;
            var result = new List<MetricAggregatorBufferV1>();

            for (var offset = startOffset; offset < accessor.Capacity; offset += buffer.Length)
            {
                var agg = new MetricAggregatorBufferV1();
                var readCount = accessor.ReadArray(offset, buffer, 0, buffer.Length);

                for(int bufferOffset = 0; bufferOffset < readCount; bufferOffset += recordSize)
                {
                    agg.Deserialize(buffer.AsSpan(bufferOffset, recordSize));
                }
                if (agg.BucketStartTimestamp > to)
                {
                    //await logger.LogTraceAsync($"Reached the end of the time range at position {offset}. Agg[{agg}]. File: {filePath}", cancellationToken);
                    // Reached the end of the time range
                    break;
                }
                result.Add(agg);
            }

            return result;
        }

        public void Release()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            accessor?.Dispose();
            synchronizationContext?.ReleaseReader();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
