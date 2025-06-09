using Common.Primitives.Log;
using System.IO;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.MetricsCollector.Configuration;

namespace TrueOrigin.MetricsCollector.Collectors
{
    internal class LogFileErrorCollector : ICollector
    {
        private readonly MetricDescription metricDescription;
        private readonly IEnumerable<InstanceConfiguration> instances;
        private readonly string dimensionName;
        private readonly ILogger logger;
        
        private DateTime lastRun;

        public LogFileErrorCollector(MetricDescription metricDescription,
                                     IEnumerable<InstanceConfiguration> instances,
                                     ILogger logger)
        {
            this.metricDescription = metricDescription;
            this.instances = instances;
            dimensionName = metricDescription.DimensionName.ToLower();
            this.logger = logger;

            lastRun = DateTime.UtcNow.AddHours(-1);
        }

        public async Task<IEnumerable<MetricData>> CollectMetrics(CancellationToken cancellationToken)
        {
            var result = new List<MetricData>();
            var now = DateTime.UtcNow;
            foreach (var instance in instances)
            {
                try
                {
                    await logger.LogInfoAsync($"Checking error log messages for '{instance.Dimension}'...", cancellationToken);
                    var metrics = await CollectErrorMetrics(instance.Dimension, instance.Value, now, cancellationToken);

                    result.AddRange(metrics);
                }
                catch (Exception ex)
                {
                    await logger.LogErrorAsync($"Couldn't collect '{instance.Dimension}' folder size metric: {ex.Message}", ex, cancellationToken);
                }
            }

            lastRun = now;

            return result;
        }

        private async Task<IEnumerable<MetricData>> CollectErrorMetrics(string dimensionValue, string logFolder, DateTime now, CancellationToken cancellationToken)
        {
            var logFiles = Directory.GetFiles(logFolder);

            var iter = lastRun;
            var result = new List<MetricData>();
            await logger.LogInfoAsync($"Reading logs between {iter} and {now}", cancellationToken);
            while (iter.Date <= now.Date)
            {
                var dateString = iter.Date.ToString("yyyy-MM-dd");
                var selectedLogFiles = logFiles.Where(p => p.Contains("critical") && p.Contains(dateString));
                if (selectedLogFiles.Count() > 1)
                {
                    await logger.LogWarningAsync($"Multiple log files are matching criteria: 'critical' + {dateString}", cancellationToken);
                    await logger.LogWarningAsync($"{string.Join("; ", selectedLogFiles)}", cancellationToken);
                }
                if (selectedLogFiles.Count()  == 0)
                {
                    await logger.LogWarningAsync($"Couldn't find any log files for {iter}:{now} in {logFolder}", cancellationToken);
                    return Enumerable.Empty<MetricData>();
                }

                var totalWarnings = 0;
                var totalErrors = 0;
                foreach(var logPath in selectedLogFiles)
                {
                    (var warnings, var errors) = await CountErrors(logPath, iter, now, cancellationToken);
                    totalWarnings += warnings;
                    totalErrors += errors;
                }

                await logger.LogInfoAsync($"{totalWarnings} warnings on {iter.Date}", cancellationToken);
                await logger.LogInfoAsync($"{totalErrors} errors on {iter.Date}", cancellationToken);

                var warningDimensions = $"{dimensionName}:{dimensionValue};level:warning";
                var errorDimensions = $"{dimensionName}:{dimensionValue};level:error";
                result.Add(new MetricData(now, totalWarnings, metricDescription.Namespace, metricDescription.Name, warningDimensions));
                result.Add(new MetricData(now, totalErrors, metricDescription.Namespace, metricDescription.Name, errorDimensions));

                iter = iter.AddDays(1);
            }

            return result;
        }

        private async Task<(int Warnings, int Errors)> CountErrors(string logPath, DateTime start, DateTime end, CancellationToken cancellationToken)
        {
            var warnings = 0;
            var errors = 0;
            var lines = await File.ReadAllLinesAsync(logPath, cancellationToken);
            await logger.LogDebugAsync($"Counting error logs from {logPath}", cancellationToken);
            foreach(var line in lines)
            {
                // TODO Filter by date

                if (line.Contains("[Warning]"))
                {
                    warnings++;
                }
                if (line.Contains("[Error  ]")) 
                {
                    errors++;
                }
            }

            return (warnings, errors);
        }
    }
}
