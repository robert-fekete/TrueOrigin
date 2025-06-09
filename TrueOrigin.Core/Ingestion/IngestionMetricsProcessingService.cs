using Microsoft.Extensions.Hosting;
using TrueOrigin.Core.Configuration;

namespace TrueOrigin.Core.Ingestion
{
    internal class IngestionMetricsProcessingService : BackgroundService
    {
        private readonly ServerConfig config;
        private readonly FileProcessor fileProcessor;

        public IngestionMetricsProcessingService(ServerConfig config, FileProcessor fileProcessor)
        {
            this.config = config;
            this.fileProcessor = fileProcessor;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            await Task.Yield(); // This is needed as the code blocks the ASP.NET startup thread until the first yield
            while (!cancellationToken.IsCancellationRequested)
            {
                await fileProcessor.ProcessFolders(cancellationToken);

                await Task.Delay(config.ProcessingLoopSleepTime, cancellationToken);
            }
        }
    }
}
