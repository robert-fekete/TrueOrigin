using TrueOrigin.Core.DataStore.Serialization;

namespace TrueOrigin.Core.DataStore
{
    internal interface IMetricReader : IDisposable
    {
        Task<IReadOnlyList<MetricBucketBuffer>> GetBuckets(DateTime from, DateTime to, CancellationToken cancellationToken);
        Task<(IReadOnlyList<MetricBucketBuffer>, int EndIndex)> GetBuckets(DateTime from, DateTime to, int startIndex, int limit, CancellationToken cancellationToken);
        bool IsDone(int endIndex);
    }
}