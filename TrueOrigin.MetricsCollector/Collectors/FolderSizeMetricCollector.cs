using Common.Primitives.Log;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector.Collectors
{
    internal class FolderSizeMetricCollector : ICollector
    {
        private readonly MetricDescription metricDescription;
        private readonly IEnumerable<InstanceConfiguration> instances;
        private readonly IShellCommand command;
        private readonly string dimension;
        private readonly ILogger logger;

        public FolderSizeMetricCollector(MetricDescription metricDescription,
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
            foreach(var instance in instances)
            {
                try
                {
                    await logger.LogInfoAsync($"Checking folder size for '{instance.Dimension}'...", cancellationToken);
                    var valueKB = await CollectFolderSize(instance.Value, cancellationToken);
                    var valueMB = (long)Math.Round(valueKB / 1024.0);
                    metrics.Add(new MetricData(DateTime.UtcNow, valueMB, metricDescription.Namespace, metricDescription.Name, $"{dimension}:{instance.Dimension}"));
                }
                catch(Exception ex)
                {
                    await logger.LogErrorAsync($"Couldn't collect '{instance.Dimension}' folder size metric: {ex.Message}", ex, cancellationToken);
                }
            }

            return metrics;
        }

        public async Task<long> CollectFolderSize(string path, CancellationToken cancellationToken)
        {
            (var output, var error) = await command.Run("du", "--max-depth=0 {0}", cancellationToken, path);
            if (!string.IsNullOrEmpty(error))
            {
                throw new InvalidOperationException($"Error stream is not empty: {error}");
            }

            return ParseOutput(output, command.TransformPathToLinux(path));
        }

        private static long ParseOutput(string output, string path)
        {
            var lines = output.Split(Environment.NewLine);
            foreach(var line in lines)
            {
                if (line.Contains(path))
                {
                    var parts = line.Split('\t');
                    if (long.TryParse(parts[0], out var value))
                    {
                        return value;
                    }
                    else
                    {
                        throw new InvalidOperationException($"Couldn't parse output value: {line}. Value is not a number: {parts[0]}");
                    }
                }
            }
            throw new InvalidOperationException($"Couldn't find {path} in the output: {output}");
        }
    }
}
