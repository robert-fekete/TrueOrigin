using Common.Core.Utils;

namespace TrueOrigin.Core.DataStore
{
    internal interface IMetricsStore : IDisposable
    {
        Task Aggregate(MetricDataBuffer data, BucketSize bucketSize, CancellationToken cancellationToken);
        Task<QueryResult> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, Optional<PagingToken> pagingToken, int pageSize, CancellationToken cancellationToken);
    }
}
