using Common.Core.Utils;

namespace TrueOrigin.Core
{
    public interface IMetricsService : IDisposable
    {
        Task Insert(MetricDataBuffer data, CancellationToken cancellationToken);
        Task<QueryResult> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, Optional<PagingToken> pagingToken, int pageSize, CancellationToken cancellationToken);
    }
}
