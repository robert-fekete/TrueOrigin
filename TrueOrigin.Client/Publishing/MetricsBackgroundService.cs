using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Client.Utils;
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
        private readonly PeriodicMetricEmitter queueSizeEmitter;

        private int writeSpeedMetric = 0;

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

            queueSizeEmitter = new PeriodicMetricEmitter(CreateClient(), config.QueueSizeReportingInterval);
            queueSizeEmitter.Register("True Origin", "Client Queue", "Size", () => queue.Count);
            queueSizeEmitter.Register("True Origin", "Client Object Pool", "Rented", objectPool.ReportRented);
            queueSizeEmitter.Register("True Origin", "Client Object Pool", "Returned", objectPool.ReportReturned);
            queueSizeEmitter.Register("True Origin", "Client Object Pool", "Size", objectPool.ReportSize);
            queueSizeEmitter.Register("True Origin", "Client Queue", "Write speed", () => Interlocked.Exchange(ref writeSpeedMetric, 0));
        }

        public IMetricsClient CreateClient()
        {
            return new MetricsClient(config, queue, workPublished, objectPool);
        }

        public async void ProcessQueue()
        {
            while (true)
            {
                workPublished.Wait(config.LoopSleepTime);

                logger.LogTrace($"There are {queue.Count} items in the metrics queue to process");
                while (queue.Count > 0)
                {
                    queueSizeEmitter.EmitIfNeeded();

                    if (queue.TryDequeue(out var dataPoint))
                    {
                        await filePublisher.Publish(dataPoint, CancellationToken.None);
                        objectPool.Return(dataPoint);
                        Interlocked.Increment(ref writeSpeedMetric);
                    }
                }

                logger.LogTrace($"Finished processing the metrics queue");
                workPublished.Reset();
            }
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
