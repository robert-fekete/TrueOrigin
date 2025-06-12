using TrueOrigin.MetricsCollector.Factory;

namespace TrueOrigin.MetricsCollector.Configuration
{
    internal class CollectorConfiguration
    {
        public MetricDescription MetricDescription { get; set; }
        public IEnumerable<InstanceConfiguration> Instances { get; set; }
        public CollectorType Type {get; set;}
        public ScheduleConfiguration Schedule { get; set; }
    }

    internal class InstanceConfiguration
    {
        public string Dimension { get; set; }
        public string Value { get; set; }
    }
}
