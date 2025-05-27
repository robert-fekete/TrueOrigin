using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.Core.InternalMetrics
{
    public class MetricsProcessor
    {
        private static readonly TimeSpan TTL = TimeSpan.FromSeconds(5);
        private static readonly string INTERNAL_NAMESPACE = "True Origin";

        private readonly IMetricsService service;
        private readonly MetricsQueue queue;
        private readonly MetricDataBuffer metricsBucketBuffer = new ();

        private readonly Dictionary<MetricsKey, Entry> metrics = new();

        internal MetricsProcessor(IMetricsService service, MetricsQueue queue)
        {
            this.service = service;
            this.queue = queue;
        }

        public WaitHandle[] GetWaitHandles(CancellationToken cancellationToken)
        {
            var waitHandles = new WaitHandle[] { queue.WorkPublishedEvent, cancellationToken.WaitHandle };
            return waitHandles;
        }

        public async Task Process(CancellationToken cancellationToken)
        {
            while(!cancellationToken.IsCancellationRequested && queue.TryDequeue(out var entry))
            {
                await Aggregate(entry, cancellationToken);
            }
        }

        private async Task Aggregate((MetricsKey, long) entry, CancellationToken cancellationToken)
        {
            (var key, var value) = entry;

            metricsBucketBuffer.Reset(INTERNAL_NAMESPACE, key.Topic, key.Instance, key.Type, DateTime.UtcNow, value);
            await service.Insert(metricsBucketBuffer.Data, cancellationToken);

            // TODO enable aggregating
            //if (!metrics.ContainsKey(key))
            //{
            //    metrics[key] = new Entry(value);
            //    return;
            //}

            //if (metrics[key].IsExpired)
            //{
            //    metricsBucketBuffer.Reset(INTERNAL_NAMESPACE, key.Topic, key.Instance, key.Type, DateTime.UtcNow, metrics[key].Value);
            //    await service.Insert(metricsBucketBuffer, cancellationToken);
            //    metrics[key].Reset(value);
            //}
            //else
            //{
            //    metrics[key].Increment(value);
            //}

            //// TODO Return key to object pool
        }

        private class Entry
        {
            private DateTime expiration;
            public Entry(long value)
            {
                Reset(value);
            }

            public long Value { get; internal set; }
            public bool IsExpired => expiration >= DateTime.UtcNow;

            public void Increment(long increment)
            {
                Value += increment;
            }

            public void Reset(long value)
            {
                Value = value;
                expiration = DateTime.UtcNow + TTL;
            }
        }
    }
}
