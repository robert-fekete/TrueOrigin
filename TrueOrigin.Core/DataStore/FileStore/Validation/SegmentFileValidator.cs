using System.Buffers.Binary;
using TrueOrigin.Core.DataStore.FileStore.Cache;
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

        private readonly DateTime segmentFileDate;

        private SafeMemoryMappedFileReader reader;
        private ReferenceCounted<SegmentFile>.Lease? lease;

        private volatile bool isDisposed = false;

        public SegmentFileValidator(SafeMemoryMappedFileReader reader,
                                    DateTime segmentFileDate)
            : this(null!, reader, segmentFileDate)
        { }

        public SegmentFileValidator(ReferenceCounted<SegmentFile>.Lease lease,
                                    SafeMemoryMappedFileReader reader,
                                    DateTime segmentFileDate)
        {
            this.lease = lease;
            this.reader = reader;
            this.segmentFileDate = segmentFileDate;
        }

        // TODO Check if the segment file is "sealed" (last bucket is 00:00 next day and offset is end of file)
        // Probably this is not the place for it
        internal void Validate()
        {
            var offset = 0;
            offset = ValidateMetadata(offset);

            (offset, var header) = ValidateHeader(offset);

            offset = ValidateSealedData(offset, header);

            ValidateLastBucket(offset, header);
        }

        private int ValidateMetadata(int offset)
        {
            var metadata = reader.ReadRaw(offset, 2, out var fileOffset);
            var version = metadata[0];
            if (version > 1)
            {
                throw CreateException(HEADER_NAME, $"Version number is invalid. {version} should be 1");
            }

            var isCommitted = metadata[1];
            if (isCommitted == 0)
            {
                throw CreateException(HEADER_NAME, $"Header is not committed");
            }
            if (isCommitted != 1)
            {
                throw CreateException(HEADER_NAME, $"Header Is Committed field has an incorrect value: {isCommitted}");
            }

            return fileOffset;
        }

        private (int Offset, (int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket)) ValidateHeader(int startOffset)
        {
            var header = reader.ReadRaw(startOffset, SegmentFileHeaderV1.HEADER_SIZE, out var fileOffset);
            // TODO Implement header size validation after padding is added. I can append a 10101 pattern after the header
            // before the padding so I know where it ends
            //if (header.Length != SegmentFileHeaderV1.HEADER_SIZE)
            //{
            //    throw CreateException(HEADER_NAME, $"Header has an incorrect size: {header.Length}");
            //}

            var offset = 0;
            (offset, var recordSize) = ReadInt(offset, header);
            if (recordSize != MetricAggregatorBufferV1.TOTAL_SIZE)
            {
                throw CreateException(HEADER_NAME, $"Record size is incorrect: {recordSize} should be {MetricAggregatorBufferV1.TOTAL_SIZE}");
            }

            (offset, var lastBucketStartTicks) = ReadLong(offset, header);
            var lastBucketStart = new DateTime(lastBucketStartTicks, DateTimeKind.Utc);
            if (lastBucketStart != DateTime.MinValue && (lastBucketStart.Date != segmentFileDate && lastBucketStart.Date != segmentFileDate.AddDays(1)))
            {
                throw CreateException(HEADER_NAME, $"Last Bucket Start is incorrect: {lastBucketStart.Date} should be {segmentFileDate} or the next day");
            }

            (offset, var lastBucketOffset) = ReadInt(offset, header);

            (offset, var itemsInLastBucket) = ReadInt(offset, header);
            if (itemsInLastBucket < 0)
            {
                throw CreateException(HEADER_NAME, $"Number of Items in last bucket is incorrect: {itemsInLastBucket}");
            }

            // Doing this at the end, so I don't mess up the content of the current buffer
            ValidateLastBucketOffset(lastBucketOffset);

            return (fileOffset, (recordSize, lastBucketStart, lastBucketOffset, itemsInLastBucket));
        }

        private int ValidateSealedData(int offset, (int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket) header)
        {
            var previousBucketStart = DateTime.MinValue;
            while (offset < header.LastBucketOffset && offset < reader.Length)
            {
                var recordOffset = offset;
                var recordBytes = reader.ReadRaw(offset, header.RecordSize, out var newOffset);
                offset = newOffset;
                var record = ValidateRecord(recordBytes, header, recordOffset, false);
                if (previousBucketStart > record.BucketStart)
                {
                    throw CreateException(SEALED_DATA_NAME, $"Found a bucket start out of order at {recordOffset}: {record.BucketStart}");
                }
                previousBucketStart = record.BucketStart;
            }

            return offset;
        }

        private void ValidateLastBucket(int offset, (int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket) header)
        {
            if (offset != header.LastBucketOffset)
            {
                throw CreateException(HEADER_NAME, $"Last Bucket Offset is incorrect: Last bucket starts at {offset} instead of {header.LastBucketOffset}");
            }

            for (int i = 0; i < header.ItemsInLastBucket; i++)
            {
                var recordOffset = offset;
                var recordBytes = reader.ReadRaw(offset, header.RecordSize, out var newOffset);
                offset = newOffset;
                var record = ValidateRecord(recordBytes, header, recordOffset, true);
            }

            if (offset < reader.Length)
            {
                throw CreateException(HEADER_NAME, $"Data found after end of file at {offset}. {header.ItemsInLastBucket} must be incorrect");
            }
        }

        private (DateTime BucketStart, long MetricDefinitionId, long Min, long Max, long Sum, long Count) ValidateRecord(ReadOnlySpan<byte> recordBytes, (int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket) header, int recordOffset, bool isLastBucket)
        {
            var filePart = isLastBucket ? LAST_BUCKET_DATA_NAME : SEALED_DATA_NAME;
            if (recordBytes.Length < header.RecordSize)
            {
                throw CreateException(filePart, $"Record at {recordOffset} has incorrect size: {recordBytes.Length} instead of {header.RecordSize}");
            }
            var offset = 0;
            (offset, var bucketStartTicks) = ReadLong(offset, recordBytes);
            var bucketStart = new DateTime(bucketStartTicks, DateTimeKind.Utc);
            if (bucketStart.Date != segmentFileDate)
            {
                throw CreateException(filePart, $"Record at {recordOffset} has incorrect bucket start ({bucketStart}). The date should be the segment file date ({segmentFileDate}).");
            }
            if (!isLastBucket && bucketStart >= header.LastBucketStart)
            {
                throw CreateException(SEALED_DATA_NAME, $"Found a bucket start larger than Last Bucket Start({header.LastBucketStart}) at {recordOffset}: {bucketStart}");
            }
            if (isLastBucket && bucketStart != header.LastBucketStart)
            {
                throw CreateException(LAST_BUCKET_DATA_NAME, $"Found a bucket start that doesn't match the last bucket start at {recordOffset}: {bucketStart} instead of {header.LastBucketStart}");
            }

            (offset, var metricDefinitionId) = ReadLong(offset, recordBytes);
            if (metricDefinitionId < 0)
            {
                throw CreateException(filePart, $"Metric definition id in record at {recordOffset} is incorrect: {metricDefinitionId}");
            }
            (offset, var min) = ReadLong(offset, recordBytes);
            (offset, var max) = ReadLong(offset, recordBytes);
            if (max < min)
            {
                throw CreateException(filePart, $"Min/Max in record at {recordOffset} is incorrect: Min[{min}], Max[{max}]");
            }
            (offset, var sum) = ReadLong(offset, recordBytes);
            (offset, var count) = ReadLong(offset, recordBytes);
            if (count < 0)
            {
                throw CreateException(filePart, $"Count in record at {recordOffset} is incorrect: {count}");
            }
            if (count == 0 && (min != DateTime.MaxValue.Ticks || max != DateTime.MinValue.Ticks || sum != 0))
            {
                throw CreateException(filePart, $"Inconsistent record at {recordOffset}: count is zero, but value is not default ({min}/{max}/{sum})");
            }

            return (bucketStart, metricDefinitionId, min, max, sum, count);
        }

        private void ValidateLastBucketOffset(int lastBucketOffset)
        {
            if (lastBucketOffset < SegmentFileHeaderV1.HEADER_SIZE)
            {
                throw CreateException(HEADER_NAME, $"Last Bucket Offset is smaller than the header size: {lastBucketOffset}");
            }

            if (lastBucketOffset > reader.Length)
            {
                throw CreateException(HEADER_NAME, $"Last Bucket Offset is larger than the file: {lastBucketOffset} > {reader.Length}");
            }
        }

        private static (int, long) ReadLong(int offset, ReadOnlySpan<byte> buffer)
        {
            var value = BinaryPrimitives.ReadInt64BigEndian(buffer.Slice(offset, 8));
            return (offset + 8, value);
        }

        private static (int, int) ReadInt(int offset, ReadOnlySpan<byte> buffer)
        {
            var value = BinaryPrimitives.ReadInt32BigEndian(buffer.Slice(offset, 4));
            return (offset + 4, value);
        }

        private DataCorruptionException CreateException(string filePart, string reason)
        {
            return new DataCorruptionException(SEGMENT_FILE_NAME, filePart, reader.FilePath, reason);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref reader, null!)?.Dispose();
            Interlocked.Exchange(ref lease, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
