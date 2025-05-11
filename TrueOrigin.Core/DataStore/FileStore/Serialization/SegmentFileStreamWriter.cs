using Common.Primitives.Log;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SegmentFileStreamWriter
    {
        private readonly FileStream fileStream;
        private readonly SegmentFileHeaderSerializerV1 headerSerializer;
        private readonly string filePath;
        private readonly DateTime fileDate;
        private readonly ILogger logger;
        private readonly byte[] buffer;

        // TODO Use object pool for MetricAggregatorBufferV1
        public SegmentFileStreamWriter(FileStream fileStream,
                                       SegmentFileHeaderSerializerV1 headerSerializer,
                                       string filePath,
                                       DateTime fileDate,
                                       int batchSize,
                                       ILogger logger)
        {
            this.fileStream = fileStream;
            this.headerSerializer = headerSerializer;
            this.filePath = filePath;
            this.fileDate = fileDate;
            this.logger = logger;

            buffer = new byte[batchSize * Header.RecordSize];
        }

        private ISegmentFileHeader Header => headerSerializer.GetHeader();

        public async Task<IList<(MetricAggregatorBufferV1 Agg, long Position)>> LoadAggregators(CancellationToken cancellationToken)
        {
            var aggregators = new List<(MetricAggregatorBufferV1 Agg, long Position)>();

            fileStream.Seek(Header.LastBucketOffset, SeekOrigin.Begin);
            var offset = 0L;
            while (fileStream.Position < fileStream.Length)
            {
                offset = fileStream.Position;
                var readCount = await fileStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                
                for (int bufferOffset = 0; bufferOffset < readCount; bufferOffset += Header.RecordSize)
                {
                    var aggregator = new MetricAggregatorBufferV1();
                    aggregator.Deserialize(buffer.AsSpan(bufferOffset, Header.RecordSize));

                    aggregators.Add((aggregator, offset + bufferOffset));
                }
            }

            return aggregators;
        }

        public async Task WriteAggregator(MetricAggregatorBufferV1 aggregator, long position, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Updating aggregator in file at {position}", cancellationToken);

            aggregator.Serialize(buffer);
            fileStream.Seek(position, SeekOrigin.Begin);
            await fileStream.WriteAsync(buffer, 0, Header.RecordSize, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);
        }

        public async Task<long> AppendAggregator(MetricAggregatorBufferV1 newAggregator, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Updating header's number of records with {Header.NumberOfRecordsInLastBucket + 1}", cancellationToken);
            var position = Header.EndOfData;
            headerSerializer.IncrementNumberOfRecordsInLastBucket(1);

            newAggregator.Serialize(buffer);

            await logger.LogDebugAsync($"Appending new aggregator to the file at {position}", cancellationToken);
            fileStream.Seek(position, SeekOrigin.Begin);
            await fileStream.WriteAsync(buffer, 0, Header.RecordSize, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);

            return position;
        }

        public async Task Seal(CancellationToken cancellationToken)
        {
            await logger.LogInfoAsync($"Sealing segment file: {filePath}", cancellationToken);
            await CreateNewBucket(fileDate.AddDays(1), cancellationToken);
        }

        public async Task CreateNewBucket(DateTime bucketStart, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating new bucket at {bucketStart}", cancellationToken);
            headerSerializer.UpdateLastBucket(bucketStart, Header.EndOfData, 0);
        }
    }
}
