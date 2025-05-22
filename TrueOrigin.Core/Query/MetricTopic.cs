namespace TrueOrigin.Core.Query
{
    public class MetricTopic
    {
        public long Id { get; set; }
        public string Namespace { get; set; }
        public string Topic { get; set; }
        public IEnumerable<MetricDefinition> Definitions { get; set; }
    }
}