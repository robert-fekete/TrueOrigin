namespace TrueOrigin.Core.DataStore
{
    internal interface IMetricsStore : IDisposable
    {
        Task Aggregate(MetricDataBuffer data, BucketSize bucketSize, CancellationToken cancellationToken);
        Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken);
    }
}
