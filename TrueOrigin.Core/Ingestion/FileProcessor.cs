using Common.Primitives.Log;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.InternalMetrics;

namespace TrueOrigin.Core.Ingestion
{
    internal class FileProcessor
    {
        private readonly ServerConfig config;
        private readonly IMetricsService metricsService;
        private readonly MetricDataDeserializer deserializer;
        private readonly IMetricsClient metricsClient;
        private readonly ILogger logger;
        private readonly byte[] dataBuffer = new byte[4096];
        private readonly MetricData metricData = new();

        public FileProcessor(ServerConfig config,
                             IMetricsService metricsService,
                             MetricDataDeserializer deserializer,
                             IMetricsClient metricsClient,
                             ILogger logger)
        {
            this.config = config;
            this.metricsService = metricsService;
            this.deserializer = deserializer;
            this.metricsClient = metricsClient;
            this.logger = logger;
        }

        public async Task ProcessFolders(CancellationToken cancellationToken)
        {
            await logger.LogTraceAsync("Processing folders...", cancellationToken);
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            foreach (var folder in config.PublishFolderPaths)
            {
                await ProcessFolder(folder, cancellationToken);
                foreach (var subFolder in Directory.GetDirectories(folder))
                {
                    await ProcessFolder(subFolder, cancellationToken);
                }
            }
            stopwatch.Stop();
            metricsClient.Emit((long)stopwatch.Elapsed.TotalMilliseconds, "Ingestion Folder Processing Time", "action:Runtime (ms)");
            metricsClient.Emit(1, "Ingestion Folder Processing", "action:Run (times)");
        }

        private async Task ProcessFolder(string folder, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Processing folder {folder}...", cancellationToken);
            foreach (var filePath in Directory.GetFiles(folder, "*.ready").Where(p => !p.Contains("crash")).OrderBy(ParseDate))
            {
                await logger.LogDebugAsync($"Starting processing file {filePath}", cancellationToken);
                try
                {
                    using (var reader = new IngestionFileReader(filePath, logger))
                    {
                        var bytesRead = 0;
                        var endReached = false;
                        while (!endReached)
                        {
                            (bytesRead, endReached) = await reader.ReadRecord(dataBuffer, cancellationToken);
                            if (endReached)
                            {
                                await logger.LogDebugAsync($"Reached the end of the ingestion file {filePath}", cancellationToken);
                                break;
                            }

                            deserializer.Deserialize(dataBuffer, metricData);
                            await metricsService.Insert(metricData, cancellationToken);
                            await logger.LogTraceAsync($"Emitted data point: {metricData}", cancellationToken);
                        }
                    }
                    await logger.LogDebugAsync($"Finished processing file {filePath}", cancellationToken);
                    File.Delete(filePath);
                    await logger.LogDebugAsync($"Deleted file {filePath}", cancellationToken);
                }
                catch (IOException ex)
                {
                    await logger.LogErrorAsync($"IO error while processing ingestion file", ex, cancellationToken);
                }
                catch (TaskCanceledException)
                {
                    return;
                }
            }
        }

        private DateTime ParseDate(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var index = name.IndexOf("_");
            var rawDate = name.Substring(index + 1);
            return DateTime.ParseExact(rawDate, "yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
        }
    }
}
