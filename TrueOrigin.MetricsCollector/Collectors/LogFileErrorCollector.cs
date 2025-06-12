using Common.Primitives.Log;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Globalization;
using System.IO;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.MetricsCollector.Configuration;

namespace TrueOrigin.MetricsCollector.Collectors
{
    internal class LogFileErrorCollector : ICollector
    {
        private readonly MetricDescription metricDescription;
        private readonly IEnumerable<InstanceConfiguration> instances;
        private readonly TimeSpan period;
        private readonly string dimensionName;
        private readonly ILogger logger;
        
        public LogFileErrorCollector(MetricDescription metricDescription,
                                     IEnumerable<InstanceConfiguration> instances,
                                     TimeSpan period,
                                     ILogger logger)
        {
            this.metricDescription = metricDescription;
            this.instances = instances;
            this.period = period;
            dimensionName = metricDescription.DimensionName.ToLower();
            this.logger = logger;
        }

        public string Name => metricDescription.Name;

        public async Task<IReadOnlyCollection<MetricData>> CollectMetrics(CancellationToken cancellationToken)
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

            return result;
        }

        private async Task<IEnumerable<MetricData>> CollectErrorMetrics(string dimensionValue, string logFolder, DateTime now, CancellationToken cancellationToken)
        {
            var warningDimensions = $"{dimensionName}:{Path.GetFileName(dimensionValue)};level:warning";
            var errorDimensions = $"{dimensionName}:{Path.GetFileName(dimensionValue)};level:error";

            var logFiles = Directory.GetFiles(logFolder);

            var start = now - period;
            var iter = start.Date;
            var result = new List<MetricData>();
            await logger.LogInfoAsync($"Reading logs between {start} and {now}", cancellationToken);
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
                    await logger.LogWarningAsync($"Couldn't find any log files for 'critical' + {dateString} in {logFolder}", cancellationToken);
                    iter = iter.AddDays(1);
                    continue;
                }

                var totalWarnings = 0;
                var totalErrors = 0;
                foreach(var logPath in selectedLogFiles)
                {
                    var bucketStart = iter.Date == start.Date ? start : iter.Date;
                    var fileMetrics = await CollectErrorMetricsFromFile(logPath,
                                                                        bucketStart,
                                                                        start,
                                                                        now,
                                                                        warningDimensions,
                                                                        errorDimensions,
                                                                        cancellationToken);
                    result.AddRange(fileMetrics);
                }

                iter = iter.AddDays(1);
            }

            return result;
        }

        private async Task<IEnumerable<MetricData>> CollectErrorMetricsFromFile(string logPath,
                                                                                DateTime bucketStart,
                                                                                DateTime start,
                                                                                DateTime end,
                                                                                string warningDimensions,
                                                                                string errorDimensions,
                                                                                CancellationToken cancellationToken)
        {
            var result = new List<MetricData>();
            var warnings = 0;
            var errors = 0;

            var iter = bucketStart;
            var nextBucket = iter.AddHours(1);
            var lines = await File.ReadAllLinesAsync(logPath, cancellationToken);
            await logger.LogDebugAsync($"Counting error logs from {logPath}", cancellationToken);
            foreach(var line in lines)
            {
                var rawDate = line.Substring(0, 17);
                if (!DateTime.TryParseExact(rawDate, "MM/dd/yy HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp))
                {
                    continue;
                }
                
                if (timestamp < start)
                {
                    continue;
                }
                if (timestamp > end)
                {
                    break;
                }
                if (timestamp >= nextBucket)
                {
                    if (warnings > 0)
                    {
                        result.Add(new MetricData(iter, warnings, metricDescription.Namespace, metricDescription.Name, warningDimensions));
                    }
                    if(errors > 0)
                    {
                        result.Add(new MetricData(iter, errors, metricDescription.Namespace, metricDescription.Name, errorDimensions));
                    }
                    warnings = 0;
                    errors = 0;
                    while (timestamp >= nextBucket)
                    {
                        iter = iter.AddHours(1);
                        nextBucket = iter.AddHours(1);
                    }
                }

                if (line.Contains("[Warning]"))
                {
                    warnings++;
                }
                if (line.Contains("[Error  ]")) 
                {
                    errors++;
                }
            }

            if (warnings > 0)
            {
                result.Add(new MetricData(iter, warnings, metricDescription.Namespace, metricDescription.Name, warningDimensions));
            }
            if (errors > 0)
            {
                result.Add(new MetricData(iter, errors, metricDescription.Namespace, metricDescription.Name, errorDimensions));
            }

            return result;
        }
    }
}
