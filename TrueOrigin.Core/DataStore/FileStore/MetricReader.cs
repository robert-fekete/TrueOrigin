using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal class MetricReader : IDisposable
    {
        private const int NO_ITEM_FOUND_POSITION = -1;

        private readonly ILogger logger;

        private ReferenceCounted<SegmentFile>.Lease lease;
        private SafeMemoryMappedFileReader reader;

        private bool isDisposed = false;

        public MetricReader(ReferenceCounted<SegmentFile>.Lease lease,
                                 SafeMemoryMappedFileReader reader,
                                 ILogger logger)
        {
            this.lease = lease;
            this.reader = reader;
            this.logger = logger;

        }

        // TODO implement paging
        public async Task<IReadOnlyCollection<MetricAggregatorBufferV1>> GetDataPoints(DateTime from, DateTime to, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            var offset = await FindStartOffset(from, cancellationToken);
            if (offset == NO_ITEM_FOUND_POSITION)
            {
                return new MetricAggregatorBufferV1[0];
            }

            var results = await GetResults(offset, to, cancellationToken);
            return results;
        }

        private async Task<int> FindStartOffset(DateTime from, CancellationToken cancellationToken)
        {
            var index = 0;
            foreach(var bucketStart in reader.ReadBucketStartDates(0))
            {
                if (bucketStart >= from)
                {
                    return index;
                }
                index++;
            }

            await logger.LogInfoAsync($"Couldn't find any buckets in file that starts after {from}: {reader.FilePath}", cancellationToken);
            return NO_ITEM_FOUND_POSITION;
        }

        private async Task<IReadOnlyCollection<MetricAggregatorBufferV1>> GetResults(int startIndex, DateTime to, CancellationToken cancellation)
        {
            var result = new List<MetricAggregatorBufferV1>();

            foreach(var bucket in reader.ReadBuckets(startIndex))
            {
                if (bucket.BucketStartTimestamp > to)
                {
                    break;
                }

                result.Add(bucket);
            }

            await logger.LogInfoAsync($"Reader read {result.Count} buckets", cancellation);
            return result;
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
