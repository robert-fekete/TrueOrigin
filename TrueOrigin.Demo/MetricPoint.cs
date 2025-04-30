namespace TrueOrigin.Demo
{
    public class MetricPoint
    {
        public string Topic { get; }
        public string Subtopic { get; }
        public DateTime TimestampUtc { get; }
        public double Value { get; }

        public MetricPoint(string topic, string subtopic, DateTime timestampUtc, double value)
        {
            Topic = topic;
            Subtopic = subtopic;
            TimestampUtc = timestampUtc;
            Value = value;
        }
    }

}
