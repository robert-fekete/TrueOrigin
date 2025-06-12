using Common.Primitives.Log;
using TrueOrigin.Core;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Factory;
using TrueOrigin.MetricsCollector.Scheduling;

namespace TrueOrigin.MetricsCollector
{
    internal class SchedulerBackgroundService : HostedService
    {
        private readonly SchedulingServiceConfiguration schedulingConfig;
        private readonly MetricsConfiguration metricsConfig;
        private readonly CollectorFactory collectorFactory;
        private readonly ScheduleFactory scheduleFactory;
        private readonly IMetricsService metricsService;
        private readonly List<IScheduledTask> tasks = new();
        private readonly ILogger logger;

        public SchedulerBackgroundService(SchedulingServiceConfiguration schedulingConfig, 
                                          MetricsConfiguration metricsConfig,
                                          CollectorFactory collectorFactory,
                                          ScheduleFactory scheduleFactory,
                                          IMetricsService metricsService,
                                          ILogger logger)
            : base("Scheduler", logger)
        {
            this.schedulingConfig = schedulingConfig;
            this.metricsConfig = metricsConfig;
            this.collectorFactory = collectorFactory;
            this.scheduleFactory = scheduleFactory;
            this.metricsService = metricsService;
            this.logger = logger;
        }

        protected override async Task InitAsync(CancellationToken cancellationToken)
        {
            await logger.LogInfoAsync($"Initializing scheduled metric collectors", cancellationToken);
            foreach (var collectorConfig in this.metricsConfig.Collectors)
            {
                await logger.LogDebugAsync($"Creating collector '{collectorConfig.MetricDescription.Name}'...", cancellationToken);
                var collector = collectorFactory.Create(collectorConfig);
                var schedule = scheduleFactory.Create(collectorConfig.Schedule);

                var task = new ScheduledMetricCollector(schedule, collector, metricsService, logger);
                tasks.Add(task);
            }
            await logger.LogInfoAsync($"Registered {tasks.Count} scheduled metric collectors", cancellationToken);
        }

        protected override async Task RunAsync(CancellationToken cancellationToken)
        {
            while(!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(schedulingConfig.LoopTime, cancellationToken);
                try
                {
                    foreach (var task in tasks)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        if (task.IsDue())
                        {
                            await task.Execute(cancellationToken);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // Clean shutdown
                }
                catch(Exception ex)
                {
                    await logger.LogErrorAsync($"Unexpected exception while scheduling tasks", ex, cancellationToken);
                }
            }
        }
    }
}
