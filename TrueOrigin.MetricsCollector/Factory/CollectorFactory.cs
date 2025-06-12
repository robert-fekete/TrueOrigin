using Common.Primitives.Log;
using TrueOrigin.MetricsCollector.Collectors;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Scheduling;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector.Factory
{
    internal class CollectorFactory
    {
        private readonly ScheduleFactory scheduleFactory;
        private readonly IShellCommand shellCommand;
        private readonly ILogger logger;

        public CollectorFactory(ScheduleFactory scheduleFactory, IShellCommand shellCommand, ILogger logger)
        {
            this.scheduleFactory = scheduleFactory;
            this.shellCommand = shellCommand;
            this.logger = logger;
        }

        public ICollector Create(CollectorConfiguration config)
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
            var period = scheduleFactory.ParsePeriod(config.Schedule.Period!);
            return new LogFileErrorCollector(config.MetricDescription, config.Instances, period, logger);
        }
    }
}
