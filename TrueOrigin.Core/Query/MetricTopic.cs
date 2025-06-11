namespace TrueOrigin.Core.Query
{
    public class MetricTopic
    {
        public long Id { get; set; }
        public string Namespace { get; set; }
        public string Topic { get; set; }
        public bool Disabled { get; set; }
        public IEnumerable<MetricDimensions> Dimensions { get; set; }
    }
}