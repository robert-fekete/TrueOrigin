using Common.Primitives.Log;
using Microsoft.Extensions.Hosting;
using TrueOrigin.Core.Configuration;

namespace TrueOrigin.Core.Ingestion
{
    internal class IngestionMetricsProcessingService : BackgroundService
    {
        private readonly ServerConfig config;
        private readonly FileProcessor fileProcessor;
        private readonly ILogger logger;

        public IngestionMetricsProcessingService(ServerConfig config, FileProcessor fileProcessor, ILogger logger)
        {
            this.config = config;
            this.fileProcessor = fileProcessor;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            await Task.Yield(); // This is needed as the code blocks the ASP.NET startup thread until the first yield
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await fileProcessor.ProcessFolders(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // Clean shutdown
                }
                catch (Exception ex)
                {
                    await logger.LogErrorAsync($"Unexpected exception while processing ingestion folders", ex, cancellationToken);
                }
                await Task.Delay(config.ProcessingLoopSleepTime, cancellationToken);
            }
        }
    }
}
