using Common.Primitives.Log;
using System.Buffers.Binary;
using System.IO;
using TrueOrigin.Core;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.Server.Configuration;

namespace TrueOrigin.Server.Processing
{
    public class FileProcessor
    {
        private readonly MetricsConfig config;
        private readonly IMetricsService metricsService;
        private readonly MetricDataDeserializer deserializer;
        private readonly ILogger logger;
        private readonly byte[] dataBuffer = new byte[4096];
        private readonly byte[] sizeBuffer = new byte[4];
        private readonly MetricData metricData = new();

        public FileProcessor(MetricsConfig config, IMetricsService metricsService, MetricDataDeserializer deserializer, ILogger logger)
        {
            this.config = config;
            this.metricsService = metricsService;
            this.deserializer = deserializer;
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
                        var endReached = false;
                        while(!endReached)
                        {
                            bytesRead = await stream.ReadAsync(sizeBuffer, 0, 4, cancellationToken);
                            if (bytesRead == 0)
                            {
                                endReached = true;
                                break;
                            }
                            else if (bytesRead != 4)
                            {
                                throw new InvalidOperationException($"{bytesRead} was read instead of 4, something is wrong");
                            }

                            int size = BinaryPrimitives.ReadInt32BigEndian(sizeBuffer);
                            bytesRead = await stream.ReadAsync(dataBuffer, 0, size, cancellationToken);
                            if (bytesRead == 0)
                            {
                                endReached = true;
                                break;
                            }
                            else if (bytesRead != size)
                            {
                                throw new InvalidOperationException($"{bytesRead} was read instead of {size}, something is wrong");
                            }

                            deserializer.Deserialize(dataBuffer, metricData);
                            await logger.LogTraceAsync($"Deserialized data point: {metricData}", cancellationToken);
                            await metricsService.Insert(metricData, cancellationToken);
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
    }
}
