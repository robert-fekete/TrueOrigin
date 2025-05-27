using Common.Core.Utils;
using Common.Primitives.Log;
using TrueOrigin.Core.Cache.Leasing;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.InternalMetrics;

namespace TrueOrigin.Core.DataStore.LifeCycle
{
    internal class SegmentFileAccessCache : ISegmentFileAccessCache
    {
        private static readonly string INSTANCE_NAME = "Segment File Access Cache";
        private static readonly string DEFAULT = "default";
        private static readonly TimeSpan TIME_TO_LIVE = TimeSpan.FromMinutes(15);
        private const int MAX_RETRY = 3;

        private readonly IMetricsClient metricsClient;
        private readonly ILogger logger;
        
        private LeaseCache<SegmentFileKey, IMetricAggregator> cache;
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

        // TODO: This method might not make any sense. Other then creating the SegmentFileKey and the retry, it doesn't do anything
        // This could also move to a different class? MetricReaderFactory? 
        public async Task<Optional<IMetricReader>> TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            metricsClient.Emit(1, "Reader created", $"namespace:{@namespace};topic:{topic}");

            // No need to retry this - it only returns empty if the file doesn't exist (Disposed segment file is retried in the cache)
            var key = new SegmentFileKey(@namespace, topic, bucketSize, segmentFileDate);
            var optionalFile = await accessFactory.TryCreateMetricReader(key, cancellationToken);  

            return optionalFile;
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref accessFactory, null!)?.Dispose();
            Interlocked.Exchange(ref cache, null!)?.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
