namespace TrueOrigin.Core.DataStore
{
    internal interface IMetricsStore
    {
        //Task<MetricsAggregator> GetAggregator(string @namespace, string topic, string instance, string type, DateTime timestamp, BucketSize bucketSize, CancellationToken cancellationToken);
        //Task UpdateAggregator(string @namespace, string topic, BucketSize bucketSize, MetricsAggregator aggregator, CancellationToken cancellationToken);
        Task Aggregate(MetricDataBuffer data, BucketSize bucketSize, CancellationToken cancellationToken);
        Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken);
    }
}
