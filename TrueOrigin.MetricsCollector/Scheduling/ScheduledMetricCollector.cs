using Common.Primitives.Log;
using TrueOrigin.MetricsCollector.Collectors;

namespace TrueOrigin.MetricsCollector.Scheduling
{
    internal class ScheduledMetricCollector : ScheduledTask
    {
        private readonly ICollector collector;

        public ScheduledMetricCollector(Schedule schedule, ICollector collector, ILogger logger)
            :base(schedule, collector.Name, logger)
        {
            this.collector = collector;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            var metrics = await collector.CollectMetrics(cancellationToken);

            throw new NotImplementedException();
        }
    }
}
