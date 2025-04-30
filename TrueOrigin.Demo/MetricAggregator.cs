namespace TrueOrigin.Demo
{
    public class MetricAggregator
    {
        public DateTime timestamp;
        public double Min = double.MaxValue;
        public double Max = double.MinValue;
        public double Sum = 0;
        public int Count = 0;

        public MetricAggregator(DateTime timestamp, double min, double max, double sum, int count)
        {
            this.timestamp = timestamp;
            Min = min;
            Max = max;
            Sum = sum;
            Count = count;
        }

        public void Add(double value)
        {
            if (value < Min) Min = value;
            if (value > Max) Max = value;
            Sum += value;
            Count++;
        }

        public double Get(AggregationType type)
        {
            return type switch
            {
                AggregationType.Min => Min,
                AggregationType.Max => Max,
                AggregationType.Sum => Sum,
                AggregationType.Count => Count,
                AggregationType.Average => Count == 0 ? 0 : Sum / Count,
                _ => 0
            };
        }

        internal string Serialize(string subtopic)
        {
            return $"{timestamp:o}|{subtopic}|{Min}|{Max}|{Sum}|{Count}";
        }
    }

}
