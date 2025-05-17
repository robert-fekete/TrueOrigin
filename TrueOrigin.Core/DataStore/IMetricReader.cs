using TrueOrigin.Core.DataStore.Serialization;

namespace TrueOrigin.Core.DataStore
{
    internal interface IMetricReader : IDisposable
    {
        Task<IReadOnlyCollection<MetricBucketBuffer>> GetBuckets(DateTime from, DateTime to, CancellationToken cancellationToken);
    }
}