using Common.Primitives.Log;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.MetricsCollector.Collectors;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Factory;

namespace TrueOrigin.MetricsCollector
{
    internal class MetricsCollector
    {
        private readonly MetricsConfiguration config;
        private readonly CollectorFactory factory;
        private readonly ILogger logger;

        public MetricsCollector(MetricsConfiguration config, CollectorFactory factory, ILogger logger)
        {
            this.config = config;
            this.factory = factory;
            this.logger = logger;
        }

        public async Task Run(CancellationToken cancellationToken)
        {
            var collectors = await CreateCollectors(cancellationToken);
            foreach (var collector in collectors)
            {
                var metrics = await collector.CollectMetrics(cancellationToken);
                await PublishMetrics(metrics, cancellationToken);
            }
        }

        private Task PublishMetrics(IEnumerable<MetricData> metrics, CancellationToken cancellationToken)
        {
            foreach(var metric in metrics)
            {
                Console.WriteLine(metric);
            }

            return Task.CompletedTask;
        }

        private async Task<IEnumerable<ICollector>> CreateCollectors(CancellationToken cancellationToken)
        {
            var collectors = new List<ICollector>();
            foreach(var collectorConfig in config.Collectors)
            {
                await logger.LogInfoAsync($"Creating collector '{collectorConfig.MetricDescription.Name}'...", cancellationToken);
                var collector = factory.CreateCollector(collectorConfig);
                collectors.Add(collector);
            }

            await logger.LogInfoAsync($"Created {collectors.Count} collectors", cancellationToken);
            return collectors;
        }
    }
}
