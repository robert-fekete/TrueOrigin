namespace TrueOrigin.MetricsCollector.Configuration
{
    internal class MetricsConfiguration
    {
        public SchedulingServiceConfiguration SchedulingService { get; set; }
        public IEnumerable<CollectorConfiguration> Collectors { get; set; }
    }
}
