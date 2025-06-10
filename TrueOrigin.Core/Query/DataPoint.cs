namespace TrueOrigin.Core.Query
{
    public class DataPoint
    {
        private readonly int averagingUnit;

        public DataPoint(string @namespace, string topic, string dimensions, long dimensionsId, DateTime timestamp, long min, long max, long sum, long count, int averagingUnit)
        {
            Namespace = @namespace;
            Topic = topic;
            Dimensions = dimensions;
            DimensionsId = dimensionsId;
            Timestamp = timestamp;
            Min = min;
            Max = max;
            Sum = sum;
            Count = count;
            this.averagingUnit = averagingUnit;
        }

        public string Namespace { get; }
        public string Topic { get; }
        public string Dimensions { get; }
        public long DimensionsId { get; }
        public DateTime Timestamp { get; }
        public long Min { get; }
        public long Max { get; }
        public long Sum { get; }
        public long Count { get; }
        public decimal Average => Sum == Count ? (decimal)Count / averagingUnit : (decimal)Sum / Count;

        public override string ToString()
        {
            return $"{Timestamp} {Namespace}\\{Topic}\\{Dimensions}: Min[{Min}], Max[{Max}], Sum[{Sum}], Count[{Count}], Avg[{Average}]";
        }
    }
}
