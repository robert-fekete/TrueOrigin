namespace TrueOrigin.Core.Query
{
    public class MetricDimensions
    {
        public long Id { get; set; }
        public long TopicId { get; set; }
        public string Dimensions { get; set; }
        public bool Disabled { get; set; }
    }
}