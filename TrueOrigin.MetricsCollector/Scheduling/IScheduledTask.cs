namespace TrueOrigin.MetricsCollector.Scheduling
{
    internal interface IScheduledTask
    {
        bool IsDue();
        Task Execute(CancellationToken cancellationToken);
    }
}
