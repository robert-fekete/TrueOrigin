using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.MetricsCollector.Collectors
{
    internal interface ICollector
    {
        string Name { get; }
        Task<IReadOnlyCollection<MetricData>> CollectMetrics(CancellationToken cancellationToken);
    }
}
