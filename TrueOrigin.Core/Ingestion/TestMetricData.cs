namespace TrueOrigin.Core.Ingestion
{
    public class TestMetricData : IMetricData
    {
        public TestMetricData(DateTime timestamp, long value, string @namespace, string topic, string dimensions)
        {
            Namespace = @namespace;
            Topic = topic;
            Dimensions = dimensions;
            Timestamp = timestamp;
            Value = value;
        }

        public string Namespace { get; }

        public string Topic { get; }

        public string Dimensions { get; }

        public DateTime Timestamp { get; }

        public long Value { get; }
    }
}
