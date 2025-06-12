using Common.Primitives.Log;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector.Collectors
{
    internal class FreeDiskSpaceCollector : ICollector
    {
        private readonly MetricDescription metricDescription;
        private readonly IEnumerable<InstanceConfiguration> instances;
        private readonly IShellCommand command;
        private readonly string dimension;
        private readonly ILogger logger;

        public FreeDiskSpaceCollector(MetricDescription metricDescription,
                                      IEnumerable<InstanceConfiguration> instances,
                                      IShellCommand command,
                                      ILogger logger)
        {
            this.metricDescription = metricDescription;
            this.instances = instances;
            this.command = command;
            dimension = metricDescription.DimensionName.ToLower();
            this.logger = logger;
        }

        public string Name => metricDescription.Name;

        public async Task<IReadOnlyCollection<MetricData>> CollectMetrics(CancellationToken cancellationToken)
        {
            var metrics = new List<MetricData>();
            foreach (var instance in instances)
            {
                try
                {
                    await logger.LogInfoAsync($"Checking disk space for '{instance.Dimension}'...", cancellationToken);
                    var valueKB = await CollectAvailableDiskSpace(instance.Value, cancellationToken);
                    var valueGB = (long)Math.Round(valueKB / 1024.0 / 1024);
                    metrics.Add(new MetricData(DateTime.UtcNow, valueGB, metricDescription.Namespace, metricDescription.Name, $"{dimension}:{instance.Dimension}"));
                }
                catch (Exception ex)
                {
                    await logger.LogErrorAsync($"Couldn't collect '{instance.Dimension}' disk space metric: {ex.Message}", ex, cancellationToken);
                }
            }

            return metrics;
        }

        private async Task<long> CollectAvailableDiskSpace(string partition, CancellationToken cancellationToken)
        {
            (var output, var error) = await command.Run("df", "", cancellationToken);
            if (!string.IsNullOrEmpty(error))
            {
                throw new InvalidOperationException($"Error stream is not empty: {error}");
            }

            return ParseOutput(output, partition);
        }

        private static long ParseOutput(string output, string partition)
        {
            var lines = output.Split(Environment.NewLine);
            foreach (var line in lines)
            {
                if (line.StartsWith(partition))
                {
                    var parts = line.Split(' ').Where(s => s != "").ToArray();
                    var rawValue = parts[3];
                    if (long.TryParse(rawValue, out var value))
                    {
                        return value;
                    }
                    else
                    {
                        throw new InvalidOperationException($"Couldn't parse output value: {line}. Value is not a number: {rawValue}");
                    }
                }
            }
            throw new InvalidOperationException($"Couldn't find {partition} in the output: {output}");
        }
    }
}
