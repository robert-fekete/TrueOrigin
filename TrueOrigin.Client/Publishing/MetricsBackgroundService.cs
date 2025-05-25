using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Client.Utils;
using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.Client.Publishing
{
    internal class MetricsBackgroundService : IInitializable, IDisposable
    {
        private readonly MetricsBufferObjectPool objectPool;
        private readonly ILogger logger;
        private readonly ConcurrentQueue<MetricDataBuffer> queue = new();
        private readonly AutoResetEvent workPublished = new(false);
        private readonly Thread worker;
        private readonly MetricsConfig config;
        private readonly FilePublisher filePublisher;
        private readonly PeriodicMetricEmitter queueSizeEmitter;
        private CancellationTokenSource cts = new CancellationTokenSource();

        private volatile bool isDisposed = false;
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
            var waitHandles = new WaitHandle[] { workPublished, cts.Token.WaitHandle }; 
            while (!isDisposed && !cts.IsCancellationRequested)
            {
                // TODO: It might make sense to remove the timout as we would only lose the last
                // metric. 
                // We wake the thread up after the loop sleep time, so we can True Origin client
                // emit metrics. Otherwise True Origin metrics are not emitted when the client
                // process hasn't emitted metrics for a while.
                var indexOfWaitHandleTriggered = WaitHandle.WaitAny(waitHandles, config.LoopSleepTime);
                if (indexOfWaitHandleTriggered == 1)
                {
                    await logger.LogInfoAsync($"Metric client background service was cancelled", CancellationToken.None);
                    break;
                }
                queueSizeEmitter.EmitIfNeeded();

                await logger.LogTraceAsync($"There are {queue.Count} items in the metrics queue to process", cts.Token);
                while (queue.Count > 0)
                {
                    queueSizeEmitter.EmitIfNeeded();

                    if (queue.TryDequeue(out var dataPoint))
                    {
                        try
                        {
                            await filePublisher.Publish(dataPoint, cts.Token);
                            Interlocked.Increment(ref writeSpeedMetric);
                        }
                        finally
                        {
                            objectPool.Return(dataPoint);
                        }
                    }
                }

                await logger.LogTraceAsync($"Finished processing the metrics queue", cts.Token);
            }

            await logger.LogTraceAsync($"Object was disposed, stopping processing loop", cts.Token);
        }

        async Task IInitializable.InitAsync(CancellationToken cancellationToken)
        {
            await filePublisher.InitAsync(cancellationToken);

            await logger.LogDebugAsync($"Starting the metrics processing background thread", cancellationToken);
            worker.Start();
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            var oldCts = Interlocked.Exchange(ref cts, null!);
            if (oldCts is null)
            {
                return; // More thread safe way of checking if dispose was already called
            }
            oldCts?.Cancel();
            oldCts?.Dispose();
            filePublisher?.Dispose();
            worker.Join(TimeSpan.FromSeconds(1));
            workPublished.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
