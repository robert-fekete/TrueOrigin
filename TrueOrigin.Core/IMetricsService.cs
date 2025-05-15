namespace TrueOrigin.Core
{
    public interface IMetricsService : IDisposable
    {
        Task Insert(MetricDataBuffer data, CancellationToken cancellationToken);
        Task<IEnumerable<DataPoint>> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, CancellationToken cancellationToken);
    }
}
