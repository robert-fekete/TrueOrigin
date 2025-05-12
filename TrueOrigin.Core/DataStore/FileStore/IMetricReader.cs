using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal interface IMetricReader : IDisposable
    {
        Task<IReadOnlyCollection<MetricBucketBuffer>> GetBuckets(DateTime from, DateTime to, CancellationToken cancellationToken);
    }
}