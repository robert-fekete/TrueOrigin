using Common.Primitives.Log;
using System.IO;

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

        // TODO Use object pool for MetricBucketBuffer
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

        public string FilePath => filePath;

        public async Task<IList<(MetricBucketBuffer Bucket, long Position)>> LoadBuckets(CancellationToken cancellationToken)
        {
            var buckets = new List<(MetricBucketBuffer Bucket, long Position)>();

            fileStream.Seek(Header.LastBucketOffset, SeekOrigin.Begin);
            var offset = 0L;
            while (fileStream.Position < fileStream.Length)
            {
                offset = fileStream.Position;
                var readCount = await fileStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                
                for (int bufferOffset = 0; bufferOffset < readCount; bufferOffset += Header.RecordSize)
                {
                    var bucket = new MetricBucketBuffer();
                    bucket.Deserialize(buffer.AsSpan(bufferOffset, Header.RecordSize));

                    buckets.Add((bucket, offset + bufferOffset));
                }
            }

            return buckets;
        }

        public async Task WriteBucket(MetricBucketBuffer bucket, long position, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Updating bucket in file at {position}", cancellationToken);

            if (IsSealed())
            {
                throw new InvalidOperationException($"The file is sealed, you can't append any more data");
            }


            bucket.Serialize(buffer);
            fileStream.Seek(position, SeekOrigin.Begin);
            await fileStream.WriteAsync(buffer, 0, Header.RecordSize, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);
        }

        public async Task<long> AppendBucket(MetricBucketBuffer newBucket, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Appending new bucket in file", cancellationToken);

            if (IsSealed())
            {
                throw new InvalidOperationException($"The file is sealed, you can't append any more data");
            }

            await logger.LogDebugAsync($"Updating header's number of records with {Header.NumberOfRecordsInLastBucket + 1}", cancellationToken);
            var position = Header.EndOfData;
            headerSerializer.IncrementNumberOfRecordsInLastBucket(1);

            newBucket.Serialize(buffer);

            await logger.LogDebugAsync($"Appending new bucket to the file at {position}", cancellationToken);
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

        private bool IsSealed()
        {
            // TODO Fix this! We can't use the last bucket offset as we normally "seal" the file right before starting
            // a new bucket
            //return Header.LastBucketOffset > Header.HeaderSize && Header.LastBucketOffset == fileStream.Length;
            return false;
        }
    }
}
