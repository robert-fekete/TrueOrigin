namespace TrueOrigin.Demo
{
    using System;

    public class MetricQuery
    {
        public string Topic { get; set; } = "";
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public TimeSpan BucketSize { get; set; } = TimeSpan.FromHours(1);
        public AggregationType Aggregation { get; set; } = AggregationType.Sum;
    }

}
