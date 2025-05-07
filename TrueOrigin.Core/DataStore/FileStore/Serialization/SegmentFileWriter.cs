using Common.Primitives.Initializable;
using Common.Primitives.Log;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileWriter : IInitializable, IDisposable
    {
        private const int BATCH_SIZE = 50;

        private readonly List<(MetricAggregatorBufferV1 Agg, long Position)> aggregators = new ();
        private readonly SegmentFileHeaderSerializerV1 headerSerializer;
        private readonly ILogger logger;
        private readonly SegmentFileSynchronizationContext context;
        private readonly FileStream fileStream;
        private readonly byte[] buffer;

        
        private ISegmentFileHeader header;
        private bool isDisposed = false;
        private bool isInitialized = false;

        // TODO Use object pool for MetricAggregatorBufferV1
        public SegmentFileWriter(SegmentFileSynchronizationContext context,
                                 FileStream fileStream,
                                 SegmentFileHeaderSerializerV1 headerSerializer,
                                 string filePath,
                                 ILogger logger)
        {
            this.context = context;
            this.fileStream = fileStream;
            this.headerSerializer = headerSerializer;
            FilePath = filePath;
            this.logger = logger;
            header = headerSerializer.GetHeader();
            buffer = new byte[BATCH_SIZE * header.RecordSize];
        }

        public string FilePath { get; internal set; }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            if (isInitialized)
            {
                return;
            }
            await LoadAggregators(cancellationToken);
            isInitialized = true;
        }

        internal async Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken)
        {
            if (!aggregators.Any())
            {
                await CreateNewBucket(bucketStart, cancellationToken);
            }
            else
            {
                var currentBucketStart = aggregators.First().Agg.BucketStartTimestamp;
                if (currentBucketStart > bucketStart)
                {
                    // An older data point appeared, should not happen...
                    // TODO Fix this? Reorder file? 
                    await logger.LogErrorAsync($"{bucketStart} is before our last bucket: {currentBucketStart}. Skipping for now", cancellationToken);
                }

                if (currentBucketStart < bucketStart)
                {
                    // Time to start a new bucket
                    await CreateNewBucket(bucketStart, cancellationToken);
                }
            }


            (var aggregator, var position) = await GetOrCreateAggregator(bucketStart, metricDefinitionId, cancellationToken);
            aggregator.Aggregate(value);

            await WriteAggregator(aggregator, position, cancellationToken);
            /// Use streams
            /// 1. If bucketStart is SMALLER than header.LastBucketStart -> ERROR, data corruption
            /// 2. Read NumberOfRecordsInLastBucket records from LastBucketOffset
            ///    - Keep them in memory, remember position in file
            /// 3. If bucketStart is LARGER than header.LastBucketStart
            ///    a. We need to update last bucket offset, timestamp and number of records in last bucket ON DISK
            ///    b. Reload Header
            ///    c. Notify readers to reload header
            ///    d. Drop items from memory
            ///    e. Create new aggregator for new entry and write it at the end of the file.
            /// 4. If bucketStart is the same as header.LastBucketStart then we are in the right section
            /// 5. Compare MetricDefinitionId as iterating through the records in memory
            ///    a. If found, aggregate, write, flush
            ///    b. If we reached the end of the files in memory and not found then we need to create it
            ///       - Update number of records in last bucket ON DISK
            ///       - Reload Header
            ///       - Write the record at the end, flush
        }

        private async Task CreateNewBucket(DateTime bucketStart, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating new bucket at {bucketStart}", cancellationToken);
            headerSerializer.UpdateLastBucket(bucketStart, header.EndOfData, 0);
            header = headerSerializer.GetHeader();

            aggregators.Clear();
        }

        private async Task<(MetricAggregatorBufferV1, long)> GetOrCreateAggregator(DateTime bucketStart, long metricDefinitionId, CancellationToken cancellationToken)
        {
            foreach(var entry in aggregators)
            {
                if (entry.Agg.MetricDefinitionId == metricDefinitionId)
                {
                    return entry;
                }
            }

            var newAggregator = new MetricAggregatorBufferV1();
            newAggregator.Reset(bucketStart, metricDefinitionId);
            var newPosition = await AppendAggregator(newAggregator, cancellationToken);

            aggregators.Add((newAggregator, newPosition));

            return (newAggregator, newPosition);
        }

        private async Task<long> AppendAggregator(MetricAggregatorBufferV1 newAggregator, CancellationToken cancellationToken)
        {
            await logger.LogTraceAsync($"Updating header's number of records with {header.NumberOfRecordsInLastBucket + 1}", cancellationToken);
            var position = header.EndOfData;
            headerSerializer.IncrementNumberOfRecordsInLastBucket(1);
            header = headerSerializer.GetHeader();

            newAggregator.Serialize(buffer);

            await logger.LogTraceAsync($"Appending new aggregator to the file at {header.EndOfData}", cancellationToken);
            fileStream.Seek(position, SeekOrigin.Begin);
            await fileStream.WriteAsync(buffer, 0, header.RecordSize, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);

            return position;
        }

        private async Task WriteAggregator(MetricAggregatorBufferV1 aggregator, long position, CancellationToken cancellationToken)
        {
            await logger.LogTraceAsync($"Updating aggregator in file at {position}", cancellationToken);
            
            aggregator.Serialize(buffer);
            fileStream.Seek(position, SeekOrigin.Begin);
            await fileStream.WriteAsync(buffer, 0, header.RecordSize, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);
        }

        private async Task LoadAggregators(CancellationToken cancellationToken)
        {
            aggregators.Clear();

            fileStream.Seek(header.LastBucketOffset, SeekOrigin.Begin);
            var offset = 0L;
            while (fileStream.Position != fileStream.Length)
            {
                offset = fileStream.Position;
                var readCount = await fileStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                for(int bufferOffset = 0; bufferOffset < readCount; bufferOffset+= header.RecordSize)
                {
                    var aggregator = new MetricAggregatorBufferV1();
                    aggregator.Deserialize(buffer.AsSpan(bufferOffset, header.RecordSize));

                    aggregators.Add((aggregator, offset + bufferOffset));
                }
            }

            // TODO Move somewhere else
            // Sanity check
            var differentTimestampsInBucket = aggregators.Select(agg => agg.Agg.BucketStartTimestamp).Distinct().Count();
            if (differentTimestampsInBucket > 1)
            {
                await logger.LogErrorAsync($"{FilePath} header is corrupted. Last bucket has {differentTimestampsInBucket} different timestamps.", cancellationToken);
            }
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

            fileStream?.Dispose();
            context.ReleaseWriter();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
