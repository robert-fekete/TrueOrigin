using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.MetricsCollector.Collectors
{
    internal interface ICollector
    {
        Task<IEnumerable<MetricData>> CollectMetrics(CancellationToken cancellationToken);
    }
}
