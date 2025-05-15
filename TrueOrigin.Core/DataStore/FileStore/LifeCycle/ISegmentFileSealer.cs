namespace TrueOrigin.Core.DataStore.FileStore.LifeCycle
{
    internal interface ISegmentFileSealer
    {
        Task SealFileIfNeeded(string @namespace, string topic, BucketSize bucketSize, DateTime fileDate, CancellationToken cancellationToken);
    }
}
