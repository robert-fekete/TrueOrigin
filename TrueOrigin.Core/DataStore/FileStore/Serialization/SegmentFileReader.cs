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
        private readonly SafeMemoryMappedFileReader reader;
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

            var bufferSize = BATCH_SIZE * header.RecordSize;
            logger.LogDebug($"Reader: Opening mmf from {filePath}");

            /// Note: Creating the accessor is messed up. 
            /// 1. Even though we only Read we need ReadWrite File access as the underlying stream is ReadWrite
            /// 2. Even though we only want to read a subsequence, we need to map the whole file (offset=0, size=0),
            /// otherwise you get UnauthorizedException. See more details in MemoryMappedFileDoc.md
            var accessor = memoryMappedFile.CreateViewAccessor(0, 0, MemoryMappedFileAccess.ReadWrite); 
            reader = new SafeMemoryMappedFileReader(accessor, header.LastBucketOffset, bufferSize);
        }

        // TODO implement paging
        public async Task<IReadOnlyCollection<MetricAggregatorBufferV1>> GetDataPoints(DateTime from, DateTime to, CancellationToken cancellationToken)
        {
            var offset = FindStartOffset(from);
            if (offset == NO_ITEM_FOUND_POSITION)
            {
                await logger.LogDebugAsync($"Reached the end of the written records, time range not found. File: {filePath}", cancellationToken);
                return new MetricAggregatorBufferV1[0];
            }

            var results = GetResults(offset, to);
            return results;
        }

        private IReadOnlyCollection<MetricAggregatorBufferV1> GetResults(DateTime from, DateTime to)
        {
            var result = new List<MetricAggregatorBufferV1>();

            var buffers = reader.BatchedRead(header.HeaderSize, header.RecordSize);
            foreach(var buffer in buffers)
            {
                var ticks = BinaryPrimitives.ReadInt64BigEndian(buffer.Slice(0, 8).Span);
                var bucketStart = new DateTime(ticks, DateTimeKind.Utc);
                if (bucketStart < from)
                {
                    continue;
                }

                var agg = new MetricAggregatorBufferV1();
                agg.Deserialize(buffer.Span);
                if (agg.BucketStartTimestamp > to)
                {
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
