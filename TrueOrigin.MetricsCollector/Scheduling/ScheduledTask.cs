using Common.Primitives.Log;

namespace TrueOrigin.MetricsCollector.Scheduling
{
    internal abstract class ScheduledTask : IScheduledTask
    {
        private readonly Schedule schedule;
        private readonly string name;
        protected readonly ILogger logger;

        public ScheduledTask(Schedule schedule, string name, ILogger logger)
        {
            this.schedule = schedule;
            this.name = name;
            this.logger = logger;
        }

        public bool IsDue()
        {
            return schedule.IsDue(DateTime.UtcNow);
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            await logger.LogInfoAsync($"Executing scheduled task {name}", cancellationToken);
            await ExecuteAsync(cancellationToken);

            schedule.Move(now);
        }

        protected abstract Task ExecuteAsync(CancellationToken cancellationToken);
    }
}
