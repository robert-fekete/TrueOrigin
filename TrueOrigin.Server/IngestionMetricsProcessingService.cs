using TrueOrigin.Server.Configuration;
using TrueOrigin.Server.Processing;

namespace TrueOrigin.Server
{
    public class IngestionMetricsProcessingService : BackgroundService
    {
        private readonly MetricsConfig config;
        private readonly FileProcessor fileProcessor;

        public IngestionMetricsProcessingService(MetricsConfig config, FileProcessor fileProcessor)
        {
            this.config = config;
            this.fileProcessor = fileProcessor;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await fileProcessor.ProcessFolders(cancellationToken);

                await Task.Delay(config.ProcessingLoopSleepTime, cancellationToken);
            }
        }
    }
}
