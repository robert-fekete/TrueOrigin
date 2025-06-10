using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Client.Utils;
using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.Client.Publishing
{
    internal class MetricsBackgroundService : IInitializable, IDisposable
    {
        private readonly MetricsBuilderObjectPool objectPool;
        private readonly ILogger logger;
        private readonly ConcurrentQueue<MetricDataBuilder> queue = new();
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
                                        MetricsBuilderObjectPool objectPool,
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
            queueSizeEmitter.Register(() => queue.Count, "True Origin", "Client Queue Size", ("app", config.DefaultNamespace));
            queueSizeEmitter.Register(objectPool.ReportSize, "True Origin", "Client Object Pool", ("action", "Size"), ("app", config.DefaultNamespace));
            queueSizeEmitter.Register(objectPool.ReportRented, "True Origin", "Client Object Pool", ("action", "Rented"), ("app", config.DefaultNamespace));
            queueSizeEmitter.Register(objectPool.ReportReturned, "True Origin", "Client Object Pool", ("action", "Returned"), ("app", config.DefaultNamespace));
            queueSizeEmitter.Register(objectPool.ReportCapacity, "True Origin", "Client Object Pool", ("action", "Capacity"), ("app", config.DefaultNamespace));
            queueSizeEmitter.Register(() => Interlocked.Exchange(ref writeSpeedMetric, 0), "True Origin", "Client Processing Rate", ("app", config.DefaultNamespace));
        }

        public IMetricsClient CreateClient()
        {
            return new MetricsClient(config, queue, workPublished, objectPool);
        }

        public async void ProcessQueue()
        {
            try
            {
                await Loop();
            }
            catch (OperationCanceledException)
            {
                // Noop
            }
        }

        public async Task Loop()
        {
            var waitHandles = new WaitHandle[] { workPublished, cts.Token.WaitHandle };
            while (!isDisposed)
            {
                cts.Token.ThrowIfCancellationRequested();
                // TODO: It might make sense to remove the timout as we would only lose the last
                // metric. 
                // We wake the thread up after the loop sleep time, so we can True Origin client
                // emit metrics. Otherwise True Origin metrics are not emitted when the client
                // process hasn't emitted metrics for a while.
                var indexOfWaitHandleTriggered = WaitHandle.WaitAny(waitHandles, config.LoopSleepTime);
                if (indexOfWaitHandleTriggered == 1)
                {
                    await logger.LogInfoAsync($"Metric client background service was cancelled", CancellationToken.None);
                    return;
                }
                queueSizeEmitter.EmitIfNeeded();

                await logger.LogTraceAsync($"There are {queue.Count} items in the metrics queue to process", cts.Token);
                while (queue.Count > 0)
                {
                    // Initially try to allow the loop to clean up the queue cts.Token.ThrowIfCancellationRequested();
                    queueSizeEmitter.EmitIfNeeded();

                    if (queue.TryDequeue(out var metricsData))
                    {
                        try
                        {
                            await filePublisher.Publish(metricsData, cts.Token);
                            Interlocked.Increment(ref writeSpeedMetric);
                        }
                        finally
                        {
                            objectPool.Return(metricsData);
                        }
                    }
                }

                await logger.LogTraceAsync($"Finished processing the metrics queue", cts.Token);
            }

            await logger.LogTraceAsync($"Object was disposed, stopping processing loop", CancellationToken.None);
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

            cts?.Cancel();
            worker.Join(TimeSpan.FromSeconds(10));

            cts?.Dispose();
            var oldCts = Interlocked.Exchange(ref cts, null!);
            if (oldCts is null)
            {
                return; // More thread safe way of checking if dispose was already called
            }
            filePublisher?.Dispose();
            workPublished.Dispose();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
