using System.Collections.Concurrent;

namespace TrueOrigin.Core.InternalMetrics
{
    /// <summary>
    /// This is nothing more than a queue, but I needed to extract this to break the circular
    /// dependency: MetricService <- MetricProcessor <- Queue <- Client <- MetricService 
    /// </summary>
    internal class MetricsQueue
    {
        private readonly ConcurrentQueue<(MetricsKey, long)> queue = new();

        public MetricsQueue()
        {
            WorkPublishedEvent = new AutoResetEvent(false);
        }

        public AutoResetEvent WorkPublishedEvent { get; }

        public IMetricsClient CreateClient()
        {
            return new InternalMetricsClient(queue, WorkPublishedEvent);
        }

        public bool TryDequeue(out (MetricsKey, long) entry)
        {
            return queue.TryDequeue(out entry);
        }
    }
}
