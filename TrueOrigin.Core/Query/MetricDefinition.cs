namespace TrueOrigin.Core.Query
{
    public class MetricDefinition
    {
        public long Id { get; set; }
        public long TopicId { get; set; }
        public string Instance { get; set; }
        public string Type { get; set; }
    }
}