namespace TrueOrigin.Core.Query
{
    public class DataPoint
    {
        public DataPoint(string @namespace, string topic, string instance, string type, long metricDefinitionId, DateTime timestamp, long min, long max, long sum, long count)
        {
            Namespace = @namespace;
            Topic = topic;
            Instance = instance;
            Type = type;
            MetricDefinitionId = metricDefinitionId;
            Timestamp = timestamp;
            Min = min;
            Max = max;
            Sum = sum;
            Count = count;
        }

        public string Namespace { get; }
        public string Topic { get; }
        public string Instance { get; }
        public string Type { get; }
        public long MetricDefinitionId { get; }
        public DateTime Timestamp { get; }
        public long Min { get; }
        public long Max { get; }
        public long Sum { get; }
        public long Count { get; }
        public decimal Average => (decimal)Sum / Count;

        public override string ToString()
        {
            return $"{Timestamp} {Namespace}\\{Topic}\\{Instance}\\{Type}: Min[{Min}], Max[{Max}], Sum[{Sum}], Count[{Count}], Avg[{Average}]";
        }
    }
}
