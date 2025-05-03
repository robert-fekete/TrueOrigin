using Common.Primitives.Log;
using System.Buffers.Binary;
using System.IO.MemoryMappedFiles;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class SegmentFile : IDisposable, ISegmentFileDebugView
    {
        private const int METADATA_SIZE = 8;

        private readonly ILogger logger;
        private readonly MemoryMappedFile segmentFile;
        private readonly MemoryMappedViewAccessor accessor;
        private readonly byte[] dataBuffer = new byte[MetricAggregatorBuffer.TOTAL_SIZE];
        private readonly byte[] metadataBuffer = new byte[METADATA_SIZE];
        private readonly MetricAggregatorBuffer aggregator = new();

        private bool isDisposed = false;

        public string FilePath { get; }

        public SegmentFile(string filePath, ILogger logger)
        {
            FilePath = filePath;
            this.logger = logger;
            segmentFile = MemoryMappedFile.CreateFromFile(filePath, FileMode.Open);
            // TODO: Introduce a cache that tracks for each file the last minute inserted
            // with the position where the last minute starts and the amount of data we have
            // for that minute. This way we can map only the relevant parts of the file, instead
            // of the whole file, which is important for both read and write
            // I could actually write a header entry with this info
            accessor = segmentFile.CreateViewAccessor(0, 0);
        }

        internal async Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken)
        {
            (var isEntryFound,var position) = await FindEntry(bucketStart, metricDefinitionId, cancellationToken);
            await logger.LogTraceAsync($"Updating position: {position}", cancellationToken);

            if (isEntryFound)
            {
                await ReadAggregator(position, cancellationToken);
            }
            else
            {
                aggregator.Reset(bucketStart, metricDefinitionId);
            }

            aggregator.Aggregate(value);

            await WriteAggregator(position, cancellationToken);
        }

        private async Task<(bool, long)> FindEntry(DateTime dataBucketStart, long dataMetricDefinitionId, CancellationToken cancellationToken)
        {
            var recordSize = MetricAggregatorBuffer.TOTAL_SIZE;

            for(long offset = 0; offset + recordSize <= accessor.Capacity; offset += recordSize)
            {
                accessor.ReadArray(offset, metadataBuffer, 0, metadataBuffer.Length);
                var ticks = BinaryPrimitives.ReadInt64BigEndian(metadataBuffer);
                if (ticks == 0)
                {
                    await logger.LogTraceAsync($"Didn't find existing entry for {dataBucketStart}/{dataMetricDefinitionId}. Appending after previous records at {offset}", cancellationToken);
                    return (false, offset);
                }
                var currentBucketStart = new DateTime(ticks, DateTimeKind.Utc);
                if (currentBucketStart != dataBucketStart)
                {
                    continue;
                }

                accessor.ReadArray(offset + 8, metadataBuffer, 0, metadataBuffer.Length);
                var currentMetricDefinitionId = BinaryPrimitives.ReadInt64BigEndian(metadataBuffer);
                if (currentMetricDefinitionId == dataMetricDefinitionId)
                {
                    await logger.LogTraceAsync($"Found existing entry for {dataBucketStart}/{dataMetricDefinitionId}", cancellationToken);
                    return (true, offset);
                }
            }

            await logger.LogErrorAsync($"Reached the end of the file and didn't find existing entry for {dataBucketStart}/{dataMetricDefinitionId}.", cancellationToken);
            // This is undefined behavior. We should either an empty record (ticks == 0) or find the timestamp/entry
            throw new InvalidOperationException($"Couldn't find aggregator. Segment files seems corrupted");
        }

        // WARNING: This should only be used in debug scenarios
        IReadOnlyCollection<MetricAggregatorBuffer> ISegmentFileDebugView.GetAllEntries()
        {
            var recordSize = MetricAggregatorBuffer.TOTAL_SIZE;
            var result = new List<MetricAggregatorBuffer>();

            for (long offset = 0; offset + recordSize <= accessor.Capacity; offset += recordSize)
            {
                var agg = new MetricAggregatorBuffer();
                accessor.ReadArray(offset, dataBuffer, 0, dataBuffer.Length);
                agg.Deserialize(dataBuffer);
                if (agg.MetricDefinitionId == 0)
                {
                    break;
                }
                result.Add(agg);
            }

            return result;
        }

        private async Task ReadAggregator(long position, CancellationToken cancellationToken)
        {
            accessor.ReadArray(position, dataBuffer, 0, dataBuffer.Length);
            aggregator.Deserialize(dataBuffer);
            await logger.LogTraceAsync($"Loaded aggregator: {aggregator}", cancellationToken);
        }

        private async Task WriteAggregator(long position, CancellationToken cancellationToken)
        {
            aggregator.Serialize(dataBuffer);
            accessor.WriteArray(position, dataBuffer, 0, dataBuffer.Length);
            await logger.LogTraceAsync($"Saving aggregator: {aggregator}", cancellationToken);
        }

        internal void Close()
        {
            if (isDisposed)
            {
                return;
            }

            accessor?.Dispose();
            segmentFile?.Dispose();

            isDisposed = true;
        }

        void IDisposable.Dispose()
        {
            Close();
            GC.SuppressFinalize(this);
        }
    }
}
