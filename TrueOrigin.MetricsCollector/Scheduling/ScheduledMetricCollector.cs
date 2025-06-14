using Common.Primitives.Log;
using TrueOrigin.Core;
using TrueOrigin.MetricsCollector.Collectors;

namespace TrueOrigin.MetricsCollector.Scheduling
{
    internal class ScheduledMetricCollector : ScheduledTask
    {
        private readonly ICollector collector;
        private readonly IMetricsService metricsService;

        public ScheduledMetricCollector(Schedule schedule, ICollector collector, IMetricsService metricsService, ILogger logger)
            :base(schedule, collector.Name, logger)
        {
            this.collector = collector;
            this.metricsService = metricsService;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            try
            {
                var metrics = await collector.CollectMetrics(cancellationToken);
                await logger.LogDebugAsync($"{collector.Name} collected {metrics.Count} metrics", cancellationToken);

                foreach (var metric in metrics.OrderBy(m => m.Timestamp))
                {
                    await logger.LogDebugAsync($"{metric}", cancellationToken);
                    await metricsService.Insert(metric, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"Unexpected exception while collecting metrics", ex, cancellationToken);
            }
        }
    }
}
