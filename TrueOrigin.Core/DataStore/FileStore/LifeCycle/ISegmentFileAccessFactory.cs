using Common.Core.Utils;
using TrueOrigin.Core.DataStore.FileStore.Cache;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal interface ISegmentFileAccessFactory : IDisposable
    {
        Task<MetricAggregator> CreateAggregator(SegmentFileKey key, CancellationToken cancellationToken);
        Task<Optional<MetricReader>> TryCreateMetricReader(SegmentFileKey key, CancellationToken cancellationToken);
    }
}