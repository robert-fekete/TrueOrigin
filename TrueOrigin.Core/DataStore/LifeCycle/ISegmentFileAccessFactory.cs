using Common.Core.Utils;
using TrueOrigin.Core.DataStore.Cache;

namespace TrueOrigin.Core.DataStore.LifeCycle
{
    internal interface ISegmentFileAccessFactory : IDisposable
    {
        Task<IMetricAggregator> CreateAggregator(SegmentFileKey key, CancellationToken cancellationToken);
        Task<Optional<IMetricReader>> TryCreateMetricReader(SegmentFileKey key, CancellationToken cancellationToken);
    }
}