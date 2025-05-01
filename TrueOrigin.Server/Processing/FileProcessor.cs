using Common.Primitives.Log;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TrueOrigin.Core;
using TrueOrigin.Server.Configuration;

namespace TrueOrigin.Server.Processing
{
    public class FileProcessor
    {
        private readonly MetricsConfig config;
        private readonly IMetricsService metricsService;
        private readonly ILogger logger;
        private readonly byte[] buffer = new byte[MetricDataBuffer.TOTAL_SIZE];
        private readonly MetricDataBuffer metricData = new();

        public FileProcessor(MetricsConfig config, IMetricsService metricsService, ILogger logger)
        {
            this.config = config;
            this.metricsService = metricsService;
            this.logger = logger;
        }

        public async Task ProcessFolders(CancellationToken cancellationToken)
        {
            foreach(var folder in config.PublishFolderPaths)
            {
                await logger.LogTraceAsync("Processing folders...", cancellationToken);
                await ProcessFolder(folder, cancellationToken);
            }
        }

        private async Task ProcessFolder(string folder, CancellationToken cancellationToken)
        {
            foreach(var filePath in Directory.GetFiles(folder, "*.ready").OrderBy(x => x))
            {
                await logger.LogDebugAsync($"Starting processing file {filePath}", cancellationToken);
                try
                {
                    // TODO Track the position in the file and store it in a separate file (.progress or something)
                    // When starting processing the file, check if it has a progress file and continue from there
                    // to avoid duplicating data in case the process crashed in the middle of reading and processing
                    // a file
                    using(var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        var bytesRead = 0;
                        do
                        {
                            bytesRead = await stream.ReadAsync(buffer.AsMemory(0, MetricDataBuffer.TOTAL_SIZE), cancellationToken);
                            if (bytesRead == MetricDataBuffer.TOTAL_SIZE)
                            {
                                metricData.Deserialize(buffer);
                                await metricsService.Insert(metricData, cancellationToken);
                            }
                        }
                        while (bytesRead > 0);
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
    }
}
