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

        private SegmentFileMmfReader reader;
        private ReferenceCounted<SegmentFile>.Lease? lease;

        private volatile bool isDisposed = false;

        public SegmentFileValidator(SegmentFileMmfReader reader,
                                    DateTime segmentFileDate)
            : this(null, reader, segmentFileDate)
        { }

        public SegmentFileValidator(ReferenceCounted<SegmentFile>.Lease? lease,
                                    SegmentFileMmfReader reader,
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

            var terminatorOffset = FindHeaderTerminator();
            (offset, var header) = ValidateHeader(terminatorOffset);
            offset = ValidatePadding(offset);

            offset = ValidateSealedData(offset, header);

            ValidateLastBucket(offset, header);
        }

        private int FindHeaderTerminator()
        {
            var header = reader.ReadRaw(0, 100, out var _);
            for(int i = 0; i < header.Length; i++)
            {
                var terminatorFound = true;
                for(int j = 0; j < SegmentFileHeaderSerializerV1.HEADER_TERMINATOR.Length; j++)
                {
                    if (header[i + j] != SegmentFileHeaderSerializerV1.HEADER_TERMINATOR[j])
                    {
                        terminatorFound = false;
                        break;
                    }
                }

                if (terminatorFound)
                {
                    return i;
                }
            }

            throw CreateException(HEADER_NAME, "Couldn't find header terminator in file");
        }

        private (int Offset, (int RecordSize, DateTime LastBucketStart, int LastBucketOffset, int ItemsInLastBucket)) ValidateHeader(int headerSize)
        {
            if (headerSize != SegmentFileHeaderV1.HEADER_DATA_SIZE)
            {
                throw CreateException(HEADER_NAME, $"Header has an incorrect size: {headerSize}");
            }

            var header = reader.ReadRaw(0, headerSize, out var fileOffset);
            var version = header[0];
            if (version > 1)
            {
                throw CreateException(HEADER_NAME, $"Version number is invalid. {version} should be 1");
            }

            var isCommitted = header[1];
            if (isCommitted == 0)
            {
                throw CreateException(HEADER_NAME, $"Header is not committed");
            }
            if (isCommitted != 1)
            {
                throw CreateException(HEADER_NAME, $"Header Is Committed field has an incorrect value: {isCommitted}");
            }

            var isSealed = header[2];
            if (isSealed != 0 && isSealed != 1)
            {
                throw CreateException(HEADER_NAME, $"Header Is Sealed field has incorrect value: {isSealed}");
            }

            var offset = 4;
            (offset, var recordSize) = ReadInt(offset, header);
            if (recordSize != MetricBucketBuffer.TOTAL_SIZE)
            {
                throw CreateException(HEADER_NAME, $"Record size is incorrect: {recordSize} should be {MetricBucketBuffer.TOTAL_SIZE}");
            }

            (offset, var lastBucketStartTicks) = ReadLong(offset, header);
            var lastBucketStart = new DateTime(lastBucketStartTicks, DateTimeKind.Utc);

            (offset, var lastBucketOffset) = ReadInt(offset, header);
            ValidateIsSealed(isSealed, lastBucketOffset);
            ValidateLastBucketOffset(lastBucketOffset);
            ValidateLastBucketStart(isSealed, lastBucketStart);

            (offset, var itemsInLastBucket) = ReadInt(offset, header);
            if (itemsInLastBucket < 0)
            {
                throw CreateException(HEADER_NAME, $"Number of Items in last bucket is incorrect: {itemsInLastBucket}");
            }
            var expectedFileSize = lastBucketOffset + itemsInLastBucket * recordSize;
            if (expectedFileSize != reader.Length)
            {
                throw CreateException(HEADER_NAME, $"Inconsistent header fields. Last bucket offset + number of items should add up to the file size: {expectedFileSize} != {reader.Length} (file size)");
            }

            return (fileOffset, (recordSize, lastBucketStart, lastBucketOffset, itemsInLastBucket));
        }

        private int ValidatePadding(int offset)
        {
            var padding = reader.ReadRaw(offset + 6, 18, out var newOffset); // +6 for the terminator
            for (int i = 0; i < 18; i++)
            {
                if (padding[i] != 0) 
                {
                    throw CreateException(HEADER_NAME, $"Header padding is corrupted. Garbage at {i + offset + 6} in file");
                }
            }

            return newOffset;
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

            // Disabling for now - We explicitly validate the file size using the last bucket offset, number of items and 
            // record size earlier
            //if (offset < reader.Length)
            //{
            //    throw CreateException(HEADER_NAME, $"Data found after end of file at {offset}. {header.ItemsInLastBucket} must be incorrect");
            //}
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

        private void ValidateIsSealed(byte isSealed, int lastBucketOffset)
        {
            if (isSealed == 0 && lastBucketOffset == reader.Length)
            {
                // Empty files are okay not to be sealed
                if (reader.Length != SegmentFileHeaderV1.HEADER_SIZE)
                {
                    throw CreateException(HEADER_NAME, $"Is Sealed is not set for a file that is sealed: {lastBucketOffset} == {reader.Length}");
                }
            }
            if (isSealed == 1 && lastBucketOffset != reader.Length)
            {
                throw CreateException(HEADER_NAME, $"Is Sealed is set for a file that is not sealed: {lastBucketOffset} != {reader.Length}");
            }
        }

        private void ValidateLastBucketStart(byte isSealed, DateTime lastBucketStart)
        {
            if (lastBucketStart != DateTime.MinValue)
            {
                if (isSealed == 0 && lastBucketStart.Date != segmentFileDate)
                {
                    throw CreateException(HEADER_NAME, $"Last Bucket Start is incorrect: For Unsealed files {lastBucketStart.Date} should be {segmentFileDate}");
                }
                if (isSealed == 1 && lastBucketStart.Date != segmentFileDate.AddDays(1))
                {
                    throw CreateException(HEADER_NAME, $"Last Bucket Start is incorrect: For Sealed files {lastBucketStart.Date} should be {segmentFileDate.AddDays(1)}");
                }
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
