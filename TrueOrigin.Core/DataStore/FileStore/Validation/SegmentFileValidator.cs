using System.Buffers.Binary;
using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.DataStore.FileStore.Serialization;
using TrueOrigin.Core.Exceptions;

namespace TrueOrigin.Core.DataStore.FileStore.Validation
{
    internal class SegmentFileValidator : IDisposable
    {
        private static readonly string SEGMENT_FILE_NAME = "Segment file";
        private static readonly string HEADER_NAME = "Header";
        private static readonly string SEALED_DATA_NAME = "Sealed data";
        private static readonly string LAST_BUCKET_DATA_NAME = "Last bucket data";

        private readonly SegmentFileSynchronizationContext synchronizationContext;
        private readonly MemoryMappedFile memoryMappedFile;
        private readonly MemoryMappedViewAccessor accessor;
        private readonly SafeMemoryMappedFileReader reader;
        private readonly string filePath;
        private readonly DateTime segmentFileDate;

        private volatile bool isDisposed = false;

        public SegmentFileValidator(SegmentFileSynchronizationContext context, MemoryMappedFile memoryMappedFile, long length, string filePath, DateTime segmentFileDate)
        {
            this.synchronizationContext = context;
            this.memoryMappedFile = memoryMappedFile;
            this.filePath = filePath;
            this.segmentFileDate = segmentFileDate;

            accessor = memoryMappedFile.CreateViewAccessor(0, length, MemoryMappedFileAccess.ReadWrite);
            reader = new SafeMemoryMappedFileReader(accessor, 0, accessor.Capacity, 100, filePath);
        }

        // TODO Check if the segment file is "sealed" (last bucket is 00:00 next day and offset is end of file)
        // Probably this is not the place for it
        internal void Validate()
        {
            var offset = 0;
            offset = ValidateMetadata(offset, filePath);

            var header = ValidateHeader(offset, segmentFileDate, filePath);

            offset = ValidateSealedData(header, segmentFileDate, filePath);

            ValidateLastBucket(header, segmentFileDate, offset, filePath);
        }

        private int ValidateMetadata(int offset, string filePath)
        {
            (var fileOffset, var metadata) = reader.ReadRaw(offset, 2);
            var version = metadata.Span[0];
            if (version > 1)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Version number is invalid. {version} should be 1");
            }

            var isCommitted = metadata.Span[1];
            if (isCommitted == 0)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Header is not committed");
            }
            if (isCommitted != 1)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Header Is Committed field has an incorrect value: {isCommitted}");
            }

            return fileOffset;
        }

        private (int Offset, int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket) ValidateHeader(int startOffset, DateTime segmentFileDate, string filePath)
        {
            (var fileOffset, var header) = reader.ReadRaw(startOffset, SegmentFileHeaderV1.HEADER_SIZE);
            // TODO Implement header size validation after padding is added. I can append a 10101 pattern after the header
            // before the padding so I know where it ends
            //if (header.Length != SegmentFileHeaderV1.HEADER_SIZE)
            //{
            //    throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Header has an incorrect size: {header.Length}");
            //}

            var offset = 0;
            (offset, var recordSize) = ReadInt(offset, header);
            if (recordSize != MetricAggregatorBufferV1.TOTAL_SIZE)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Record size is incorrect: {recordSize} should be {MetricAggregatorBufferV1.TOTAL_SIZE}");
            }

            (offset, var lastBucketStartTicks) = ReadLong(offset, header);
            var lastBucketStart = new DateTime(lastBucketStartTicks, DateTimeKind.Utc);
            if (lastBucketStart != DateTime.MinValue && (lastBucketStart.Date != segmentFileDate && lastBucketStart.Date != segmentFileDate.AddDays(1)))
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Last Bucket Start is incorrect: {lastBucketStart.Date} should be {segmentFileDate} or the next day");
            }

            (offset, var lastBucketOffset) = ReadInt(offset, header);

            (offset, var itemsInLastBucket) = ReadInt(offset, header);
            if (itemsInLastBucket < 0)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Number of Items in last bucket is incorrect: {itemsInLastBucket}");
            }

            // Doing this at the end, so I don't mess up the content of the current buffer
            ValidateLastBucketOffset(fileOffset, recordSize, filePath, lastBucketOffset);

            return (fileOffset, recordSize, lastBucketStart, lastBucketOffset, itemsInLastBucket);
        }

        private int ValidateSealedData((int Offset, int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket) header, DateTime segmentFileDate, string filePath)
        {
            var offset = header.Offset;
            var previousBucketStart = DateTime.MinValue;
            while (offset < header.LastBucketOffset && offset < accessor.Capacity)
            {
                var recordOffset = offset;
                (offset, var recordBytes) = reader.ReadRaw(offset, header.RecordSize);
                var record = ValidateRecord(recordBytes, header, segmentFileDate, recordOffset, filePath, false);
                if (previousBucketStart > record.BucketStart)
                {
                    throw new DataCorruptionException(SEGMENT_FILE_NAME, SEALED_DATA_NAME, filePath, $"Found a bucket start out of order at {recordOffset}: {record.BucketStart}");
                }
                previousBucketStart = record.BucketStart;
            }

            return offset;
        }

        private void ValidateLastBucket((int Offset, int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket) header, DateTime segmentFileDate, int offset, string filePath)
        {
            if (offset != header.LastBucketOffset)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Last Bucket Offset is incorrect: Last bucket starts at {offset} instead of {header.LastBucketOffset}");
            }

            for (int i = 0; i < header.ItemsInLastBucket; i++)
            {
                var recordOffset = offset;
                (offset, var recordBytes) = reader.ReadRaw(offset, header.RecordSize);
                var record = ValidateRecord(recordBytes, header, segmentFileDate, recordOffset, filePath, true);
            }

            if (offset < accessor.Capacity)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Data found after end of file at {offset}. {header.ItemsInLastBucket} must be incorrect");
            }
        }

        private (DateTime BucketStart, long MetricDefinitionId, long Min, long Max, long Sum, long Count) ValidateRecord(ReadOnlyMemory<byte> recordBytes, (int Offset, int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket) header, DateTime segmentFileDate, int recordOffset, string filePath, bool isLastBucket)
        {
            var filePart = isLastBucket ? LAST_BUCKET_DATA_NAME : SEALED_DATA_NAME;
            if (recordBytes.Length < header.RecordSize)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, filePart, filePath, $"Record at {recordOffset} has incorrect size: {recordBytes.Length} instead of {header.RecordSize}");
            }
            var offset = 0;
            (offset, var bucketStartTicks) = ReadLong(offset, recordBytes);
            var bucketStart = new DateTime(bucketStartTicks, DateTimeKind.Utc);
            if (bucketStart.Date != segmentFileDate)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, filePart, filePath, $"Record at {recordOffset} has incorrect bucket start ({bucketStart}). The date should be the segment file date ({segmentFileDate}).");
            }
            if (!isLastBucket && bucketStart >= header.LastBucketStart)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, SEALED_DATA_NAME, filePath, $"Found a bucket start larger than Last Bucket Start({header.LastBucketStart}) at {recordOffset}: {bucketStart}");
            }
            if (isLastBucket && bucketStart != header.LastBucketStart)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, LAST_BUCKET_DATA_NAME, filePath, $"Found a bucket start that doesn't match the last bucket start at {recordOffset}: {bucketStart} instead of {header.LastBucketStart}");
            }

            (offset, var metricDefinitionId) = ReadLong(offset, recordBytes);
            if (metricDefinitionId < 0)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, filePart, filePath, $"Metric definition id in record at {recordOffset} is incorrect: {metricDefinitionId}");
            }
            (offset, var min) = ReadLong(offset, recordBytes);
            (offset, var max) = ReadLong(offset, recordBytes);
            if (max < min)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, filePart, filePath, $"Min/Max in record at {recordOffset} is incorrect: Min[{min}], Max[{max}]");
            }
            (offset, var sum) = ReadLong(offset, recordBytes);
            (offset, var count) = ReadLong(offset, recordBytes);
            if (count < 0)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, filePart, filePath, $"Count in record at {recordOffset} is incorrect: {count}");
            }
            if (count == 0 && (min != DateTime.MaxValue.Ticks || max != DateTime.MinValue.Ticks || sum != 0))
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, filePart, filePath, $"Inconsistent record at {recordOffset}: count is zero, but value is not default ({min}/{max}/{sum})");
            }

            return (bucketStart, metricDefinitionId, min, max, sum, count);
        }

        private void ValidateLastBucketOffset(int headerOffset, int recordSize, string filePath, int lastBucketOffset)
        {
            if (lastBucketOffset < SegmentFileHeaderV1.HEADER_SIZE)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Last Bucket Offset is smaller than the header size: {lastBucketOffset}");
            }

            //int offset = headerOffset;
            //var lastOffset = offset;
            //while (offset < accessor.Capacity)
            //{
            //    lastOffset = offset;
            //    (offset, var recordBytes) = reader.ReadRaw(offset, recordSize);
            //    if (recordBytes.Length < recordSize || IsEmptyRecord(recordBytes))
            //    {
            //        break;
            //    }
            //}

            if (lastBucketOffset > accessor.Capacity)
            {
                throw new DataCorruptionException(SEGMENT_FILE_NAME, HEADER_NAME, filePath, $"Last Bucket Offset is larger than the file: {lastBucketOffset} > {accessor.Capacity}");
            }
        }

        private static (int, long) ReadLong(int offset, ReadOnlyMemory<byte> buffer)
        {
            var value = BinaryPrimitives.ReadInt64BigEndian(buffer.Span.Slice(offset, 8));
            return (offset + 8, value);
        }

        private static (int, int) ReadInt(int offset, ReadOnlyMemory<byte> buffer)
        {
            var value = BinaryPrimitives.ReadInt32BigEndian(buffer.Span.Slice(offset, 4));
            return (offset + 4, value);
        }

        public void Dispose()
        {
            Dispose(false);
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
