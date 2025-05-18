using Common.Primitives.Log;
using TrueOrigin.Core.Cache.Leasing;
using TrueOrigin.Core.DataStore.Serialization;

namespace TrueOrigin.Core.DataStore
{
    internal class MetricReader : IDisposable, IMetricReader
    {
        private const int NO_ITEM_FOUND_POSITION = -1;

        private readonly ILogger logger;

        private ReferenceCounted<SegmentFile>.Lease lease;
        private SegmentFileMmfReader reader;

        private volatile bool isDisposed = false;

        public MetricReader(ReferenceCounted<SegmentFile>.Lease lease,
                            SegmentFileMmfReader reader,
                            ILogger logger)
        {
            this.lease = lease;
            this.reader = reader;
            this.logger = logger;

        }

        public async Task<IReadOnlyList<MetricBucketBuffer>> GetBuckets(DateTime from, DateTime to, CancellationToken cancellationToken)
        {
            (var result, var endIndex) = await GetBuckets(from, to, 0, int.MaxValue, cancellationToken);
            return result;
        }

        public async Task<(IReadOnlyList<MetricBucketBuffer>, int EndIndex)> GetBuckets(DateTime from, DateTime to, int startIndex, int limit, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            var resultIndex = await FindStartOffset(from, startIndex, cancellationToken);
            if (resultIndex == NO_ITEM_FOUND_POSITION)
            {
                return (new MetricBucketBuffer[0], (int) reader.Length);
            }

            var results = await GetResults(resultIndex, to, limit, cancellationToken);
            return results;
        }

        private async Task<int> FindStartOffset(DateTime from, int startIndex, CancellationToken cancellationToken)
        {
            var index = startIndex;
            foreach (var bucketStart in reader.ReadBucketStartDates(startIndex))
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

        private async Task<(IReadOnlyList<MetricBucketBuffer>, int EndIndex)> GetResults(int startIndex, DateTime to, int limit, CancellationToken cancellation)
        {
            var result = new List<MetricBucketBuffer>();

            var index = startIndex;
            foreach (var bucket in reader.ReadBuckets(startIndex))
            {
                if (bucket.BucketStartTimestamp > to)
                {
                    await logger.LogDebugAsync($"Reader reached to {to}. Returning early.", cancellation);
                    break;
                }

                result.Add(bucket);
                index++;

                if (result.Count == limit)
                {
                    await logger.LogDebugAsync($"Reader reached the end of limit {limit}. Returning early.", cancellation);
                    break;
                }
            }

            await logger.LogInfoAsync($"Reader read {result.Count} buckets", cancellation);
            return (result, index);
        }

        public bool IsDone(int endIndex)
        {
            return reader.IsLastIndex(endIndex);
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
