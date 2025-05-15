using Common.Primitives.Log;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal class SegmentFileSealer : ISegmentFileSealer
    {
        private readonly Dictionary<(string, string, BucketSize), DateTime> latestFileDates = new();
        private readonly ISegmentFileAccessCache cache;
        private readonly ILogger logger;

        public SegmentFileSealer(ISegmentFileAccessCache cache, ILogger logger)
        {
            this.cache = cache;
            this.logger = logger;
        }

        /// <summary>
        /// This is needed so we can seal the last bucket. The last bucket otherwise always stays "active" and
        /// never gets queried. This is not so much of a problem for 1m bucket as we only lose one minute of data, 
        /// but for 12h or 1d we lose quite a lot.
        /// Logic: When we get a data point which requires to write to the next file, we manually finalize the previous 
        /// aggregator and seal the previous file.
        /// This is not fool proof as if the server processed the minute 23:59 and then restarts before processing the minute 00:00
        /// then the aggregator is not in memory/cache for the previous day and won't get finalized. The chance for this is very low though.
        /// </summary>
        /// TODO: Add a background service that seals files after X hours when the date passed. First step: collect metric on the orphaned files
        public async Task SealFileIfNeeded(string @namespace, string topic, BucketSize bucketSize, DateTime fileDate, CancellationToken cancellationToken)
        {
            var statusKey = (@namespace, topic, bucketSize);
            if (!latestFileDates.ContainsKey(statusKey))
            {
                await logger.LogDebugAsync($"Storing previous file date for {(@namespace, topic, bucketSize)} in file sealer", cancellationToken);
                latestFileDates[statusKey] = fileDate;
                return;
            }

            var previousDate = latestFileDates[statusKey];
            if (previousDate == fileDate)
            {
                await logger.LogDebugAsync($"File date for {(@namespace, topic, bucketSize)} didn't change in file sealer", cancellationToken);
                return;
            }
            if (fileDate < previousDate)
            {
                await logger.LogErrorAsync($"File date for {(@namespace, topic, bucketSize)} is smaller than the previoius. Data is being processed out of order", cancellationToken);
                return; // Ignore the out of order data
            }

            await logger.LogInfoAsync($"File date for {(@namespace, topic, bucketSize)} is changing from {previousDate} to {fileDate} in file sealer.", cancellationToken);
            latestFileDates[statusKey] = fileDate;

            using (var lease = await cache.GetOrCreateAggregator(@namespace, topic, bucketSize, previousDate, cancellationToken))
            {
                await logger.LogInfoAsync($"Sealing file {(@namespace, topic, bucketSize, previousDate)}.", cancellationToken);
                var aggregator = lease.Value;
                await aggregator.Seal(cancellationToken);
            }
        }
    }
}
