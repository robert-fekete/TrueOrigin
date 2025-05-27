namespace TrueOrigin.Core.InternalMetrics
{
    internal struct MetricsKey
    {
        public MetricsKey(string topic, string dimensions)
        {
            Topic = topic;
            Dimensions = dimensions;
        }

        public string Topic { get; }
        public string Dimensions { get; }
    }
}
