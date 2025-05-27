using System.Collections.Concurrent;

namespace TrueOrigin.Core.InternalMetrics
{
    internal class InternalMetricsClient : IMetricsClient
    {
        private readonly ConcurrentQueue<(MetricsKey, long)> queue;
        private readonly AutoResetEvent workPublishedEvent;

        public InternalMetricsClient(ConcurrentQueue<(MetricsKey, long)> queue, AutoResetEvent workPublishedEvent)
        {
            this.queue = queue;
            this.workPublishedEvent = workPublishedEvent;
        }

        public void Emit(long value, string topic, string dimensions)
        {
            var key = new MetricsKey(topic, dimensions);
            queue.Enqueue((key, value));

            workPublishedEvent.Set();
        }
    }
}
