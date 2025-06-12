using Common.Primitives.Log;
using Microsoft.Extensions.Hosting;

namespace TrueOrigin.Core.InternalMetrics
{
    internal class InternalMetricsProcessingService : BackgroundService
    {
        private readonly MetricsProcessor metricsProcessor;
        private readonly ILogger logger;

        public InternalMetricsProcessingService(MetricsProcessor metricsProcessor, ILogger logger)
        {
            this.metricsProcessor = metricsProcessor;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            await Task.Yield(); // This is needed as the code blocks the ASP.NET startup thread until the first yield
            await logger.LogInfoAsync($"Starting internal metrics processing loop", CancellationToken.None);

            var waitHandles = metricsProcessor.GetWaitHandles(cancellationToken);
            while (!cancellationToken.IsCancellationRequested)
            {
                var indexOfWaitHandleTriggered = WaitHandle.WaitAny(waitHandles);
                if (indexOfWaitHandleTriggered == 1)
                {
                    await logger.LogInfoAsync($"Internal metrics processing background service was cancelled", CancellationToken.None);
                    break;
                }

                try
                {
                    await metricsProcessor.Process(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // Clean shutdown
                }
                catch (Exception ex)
                {
                    await logger.LogErrorAsync($"Unexpected exception while processing internal metrics", ex, cancellationToken);
                }
            }
        }
    }
}
