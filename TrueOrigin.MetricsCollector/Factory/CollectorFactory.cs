using Common.Primitives.Log;
using TrueOrigin.MetricsCollector.Collectors;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector.Factory
{
    internal class CollectorFactory
    {
        private readonly IShellCommand shellCommand;
        private readonly ILogger logger;

        public CollectorFactory(IShellCommand shellCommand, ILogger logger)
        {
            this.shellCommand = shellCommand;
            this.logger = logger;
        }

        public ICollector CreateCollector(CollectorConfiguration config)
        {
            switch (config.Type)
            {
                case CollectorType.FreeDiskSpace:
                    return CreateFreeDiskSpaceCollector(config);
                case CollectorType.FolderSize:
                    return CreateFolderSizeCollector(config);
                case CollectorType.LogFileError:
                    return CreateLogFileErrorCollector(config);
                default:
                    throw new InvalidOperationException($"Invalid collector type: {config.Type}");
            }
        }

        private ICollector CreateFolderSizeCollector(CollectorConfiguration config)
        {
            return new FolderSizeMetricCollector(config.MetricDescription, config.Instances, shellCommand, logger);
        }

        private ICollector CreateFreeDiskSpaceCollector(CollectorConfiguration config)
        {
            return new FreeDiskSpaceCollector(config.MetricDescription, config.Instances, shellCommand, logger);
        }

        private ICollector CreateLogFileErrorCollector(CollectorConfiguration config)
        {
            return new LogFileErrorCollector(config.MetricDescription, config.Instances, logger);
        }
    }
}
