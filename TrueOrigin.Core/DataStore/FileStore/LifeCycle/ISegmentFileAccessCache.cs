using Common.Core.Utils;
using TrueOrigin.Core.DataStore.FileStore.Cache;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal interface ISegmentFileAccessCache : IDisposable
    {
        Task<ReferenceCounted<IMetricAggregator>.Lease> GetOrCreateAggregator(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken);
        Task<Optional<IMetricReader>> TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken);
    }
}