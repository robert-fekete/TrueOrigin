using Common.Core.Utils;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.Core.Query;

namespace TrueOrigin.Core
{
    public interface IMetricsService : IDisposable
    {
        Task Insert(MetricDataBuffer data, CancellationToken cancellationToken);
        Task<QueryResult> Query(string @namespace, string topic, DateTime from, DateTime to, BucketSize bucketSize, Optional<PagingToken> pagingToken, int pageSize, CancellationToken cancellationToken);
        Task<QueryResult> Query(long metricDefinitionId, DateTime from, DateTime to, BucketSize bucketSize, Optional<PagingToken> pagingToken, int pageSize, CancellationToken cancellationToken);
        Task<IEnumerable<MetricTopic>> QueryAllTopics(CancellationToken cancellationToken);
    }
}
