using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Core;

namespace TrueOrigin.Client.Publishing
{
    internal class MetricsBackgroundService : IInitializable
    {
        private readonly MetricsBufferObjectPool objectPool;
        private readonly ILogger logger;
        private readonly ConcurrentQueue<MetricDataBuffer> queue = new();
        private readonly ManualResetEventSlim workPublished = new();
        private readonly Thread worker;
        private readonly MetricsConfig config;
        private readonly FilePublisher filePublisher;
        private readonly ReportingTimer queueSizeReportingTimer;
        private readonly MetricDataBuffer queueSizeDataPoint = new();

        public MetricsBackgroundService(MetricsConfig config,
                                        FilePublisher filePublisher,
                                        MetricsBufferObjectPool objectPool,
                                        ILogger logger)
        {
            worker = new Thread(ProcessQueue)
            {
                IsBackground = true
            };
            workPublished.Reset();
            this.config = config;
            this.filePublisher = filePublisher;
            this.objectPool = objectPool;
            this.logger = logger;

            queueSizeReportingTimer = new ReportingTimer(config.QueueSizeReportingInterval);
            queueSizeDataPoint.Reset(config.DefaultNamespace, "True Origin", "Client Queue Size", "default", DateTime.UtcNow, 0);
        }

        public IMetricsClient CreateClient()
        {
            return new MetricsClient(config, queue, workPublished, objectPool);
        }

        public async void ProcessQueue()
        {
            queueSizeReportingTimer.Set();

            while (true)
            {
                workPublished.Wait(config.LoopSleepTime);

                logger.LogTrace($"There are {queue.Count} items in the metrics queue to process");
                while (queue.Count > 0)
                {
                    await ReportQueueSize();
                    if (queue.TryDequeue(out var dataPoint))
                    {
                        await filePublisher.Publish(dataPoint, CancellationToken.None);
                        objectPool.Return(dataPoint);
                    }
                }

                logger.LogTrace($"Finished processing the metrics queue");
                workPublished.Reset();
            }
        }

        private async Task ReportQueueSize()
        {
            if (!queueSizeReportingTimer.IsTime())
            {
                return;
            }

            await logger.LogDebugAsync($"Reporting queue size", CancellationToken.None);
            queueSizeDataPoint.Reset(DateTime.UtcNow, queue.Count);
            await filePublisher.Publish(queueSizeDataPoint, CancellationToken.None);

            queueSizeReportingTimer.Set();
        }

        async Task IInitializable.InitAsync(CancellationToken cancellationToken)
        {
            if (!Directory.Exists(config.PublishFolderPath))
            {
                await logger.LogInfoAsync($"Creating the metrics publish folder: {config.PublishFolderPath}", cancellationToken);
                Directory.CreateDirectory(config.PublishFolderPath);
            }

            await logger.LogDebugAsync($"Starting the metrics processing background thread", cancellationToken);
            worker.Start();
        }
    }
}
