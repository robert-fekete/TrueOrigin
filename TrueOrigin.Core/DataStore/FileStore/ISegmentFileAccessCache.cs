using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore
{
    internal interface ISegmentFileAccessCache : IDisposable
    {
        Task<SegmentFileWriter> GetOrCreateWriter(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate, CancellationToken cancellationToken);
        (bool Exists, SegmentFileReader? Reader) TryGetReader(string @namespace, string topic, BucketSize bucketSize, DateTime segmentFileDate);
    }
}