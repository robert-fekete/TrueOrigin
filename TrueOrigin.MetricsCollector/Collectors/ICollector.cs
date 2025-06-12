using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.MetricsCollector.Collectors
{
    internal interface ICollector
    {
        string Name { get; }
        Task<IEnumerable<MetricData>> CollectMetrics(CancellationToken cancellationToken);
    }
}
