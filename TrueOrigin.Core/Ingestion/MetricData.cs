namespace TrueOrigin.Core.Ingestion
{
    public class MetricData : IMetricData
    {
        public MetricData() { }

        public MetricData(DateTime timestamp, long value, string @namespace, string topic, string dimensions)
        {
            Namespace = @namespace;
            Topic = topic;
            Dimensions = dimensions;
            Timestamp = timestamp;
            Value = value;
        }

        public string Namespace { get; private set; }
        public string Topic { get; private set; }
        public string Dimensions { get; private set; }
        public DateTime Timestamp { get; private set; }
        public long Value { get; private set; }

        public void Reset(DateTime timestamp, long value, string @namespace, string topic, string dimensions)
        {
            Timestamp = timestamp;
            Value = value;
            Namespace = @namespace;
            Topic = topic;
            Dimensions = dimensions;
        }

        public override string ToString()
        {
            return $"[{Timestamp}] {Namespace}/{Topic} {Dimensions}: {Value}";
        }
    }
}
