using Common.Core.Utils;
using Common.Primitives.Log;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.MetricsClient;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal class SegmentFileAccessCache : ISegmentFileAccessCache
    {
        private static readonly string INSTANCE_NAME = "Segment File Access Cache";
        private static readonly string DEFAULT = "default";
        private static readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);
        private const int MAX_RETRY = 3;

        private readonly ConcurrentCache<SegmentFileKey, IMetricAggregator> cache;
        private readonly IMetricsClient metricsClient;
        private readonly ILogger logger;
        
        private ISegmentFileAccessFactory accessFactory;

        private volatile bool isDisposed = false;

        public SegmentFileAccessCache(ISegmentFileAccessFactory accessFactory, IMetricsClient metricsClient, ILogger logger)
            : this(accessFactory, metricsClient, TIME_TO_LIVE, logger)
        { }

        public SegmentFileAccessCache(ISegmentFileAccessFactory accessFactory, IMetricsClient metricsClient, TimeSpan timeToLive, ILogger logger)
        {
            this.accessFactory = accessFactory;
            this.metricsClient = metricsClient;
            this.logger = logger;

            cache = new(timeToLive, accessFactory.CreateAggregator, logger);
        }

        public async Task<ReferenceCounted<IMetricAggregator>.Lease> GetOrCreateAggregator(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);
            for (int currentRetry = 1; currentRetry <= MAX_RETRY; currentRetry++)
            {
                var optionalLease = await cache.TryGetItem(key, cancellationToken);
                if (optionalLease.IsPresent)
                {
                    return optionalLease.Value;
                }

                await logger.LogDebugAsync($"Aggregator for {key} was disposed.", cancellationToken);
                if (currentRetry < MAX_RETRY)
                {
                    await logger.LogDebugAsync($"Retrying cache the {currentRetry + 1}. time", cancellationToken);
                }
            }

            throw new InvalidOperationException($"Couldn't create an aggregator for {key}");
        }

        // TODO cache this for 15 mins
        // Update: Think about it, do I need this? Segment file is cached and caching the reader for 15 mins would mean the memory mapped file 
        // (and the content we can access) isn't updated for 15 mins. This way we will have at least 15 mins of delay when querying.
        //
        // TODO: This method might not make any sense. Other then creating the SegmentFileKey and the retry, it doesn't do anything
        // This could also move to a different class? MetricReaderFactory? 
        public async Task<Optional<IMetricReader>> TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            // TODO Add exception handling to all Retry loops
            for (int currentRetry = 1; currentRetry <= MAX_RETRY; currentRetry++)
            {
                var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);
                // This can be tricky to retry. Maybe the file doesn't exist, maybe it was just disposed
                // Although the segment file cache only returns empty if we couldn't get the file 3 times, so probably not something we can recover from
                var optionalFile = await accessFactory.TryCreateMetricReader(key, cancellationToken);  

                return optionalFile;
            }

            return Optional.Empty<IMetricReader>();
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            metricsClient.Emit("Disposed", INSTANCE_NAME, DEFAULT, 1);
            cache.MaskAllForDisposal();
            Interlocked.Exchange(ref accessFactory, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
