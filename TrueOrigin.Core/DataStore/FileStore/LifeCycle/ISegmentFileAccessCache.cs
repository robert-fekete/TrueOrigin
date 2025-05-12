using Common.Core.Utils;

namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal interface ISegmentFileAccessCache : IDisposable
    {
        Task<IMetricAggregator> GetOrCreateWriter(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken);
        Task<Optional<IMetricReader>> TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken);
    }
}