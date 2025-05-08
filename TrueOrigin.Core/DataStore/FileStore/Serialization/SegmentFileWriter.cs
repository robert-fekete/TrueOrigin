using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.Exceptions;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileWriter : IInitializable, IDisposable
    {
        private const int BATCH_SIZE = 50;

        private readonly List<(MetricAggregatorBufferV1 Agg, long Position)> aggregators = new ();
        private readonly SegmentFileHeaderSerializerV1 headerSerializer;
        private readonly DateTime fileDate;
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
                                 DateTime fileDate,
                                 string filePath,
                                 ILogger logger)
        {
            this.context = context;
            this.fileStream = fileStream;
            this.headerSerializer = headerSerializer;
            this.fileDate = fileDate;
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

        public  async Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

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
                    return;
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
        }

        public async Task Seal(CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            await logger.LogInfoAsync($"Sealing segment file: {FilePath}", cancellationToken);
            await CreateNewBucket(fileDate.AddDays(1), cancellationToken);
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
            await logger.LogDebugAsync($"Updating header's number of records with {header.NumberOfRecordsInLastBucket + 1}", cancellationToken);
            var position = header.EndOfData;
            headerSerializer.IncrementNumberOfRecordsInLastBucket(1);
            header = headerSerializer.GetHeader();

            newAggregator.Serialize(buffer);

            await logger.LogDebugAsync($"Appending new aggregator to the file at {position}", cancellationToken);
            fileStream.Seek(position, SeekOrigin.Begin);
            await fileStream.WriteAsync(buffer, 0, header.RecordSize, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);

            return position;
        }

        private async Task WriteAggregator(MetricAggregatorBufferV1 aggregator, long position, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Updating aggregator in file at {position}", cancellationToken);
            
            aggregator.Serialize(buffer);
            fileStream.Seek(position, SeekOrigin.Begin);
            await fileStream.WriteAsync(buffer, 0, header.RecordSize, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);
        }

        private async Task LoadAggregators(CancellationToken cancellationToken)
        {
            aggregators.Clear();

            if (header.LastBucketOffset > fileStream.Length)
            {
                throw new DataCorruptionException("Segment file", "Header", FilePath, "Header last bucket offset is pointing outside of the file");
            }

            fileStream.Seek(header.LastBucketOffset, SeekOrigin.Begin);
            var offset = 0L;
            while (fileStream.Position < fileStream.Length)
            {
                offset = fileStream.Position;
                var readCount = await fileStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                if (readCount % header.RecordSize != 0)
                {
                    throw new DataCorruptionException("Segment file", "Last bucket", FilePath, "Read count is not a multiple of Record Size");
                }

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
                throw new DataCorruptionException("Segment file", "Last bucket", FilePath, "Last bucket has multiple different timestamps");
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

            context.ReleaseWriter();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
