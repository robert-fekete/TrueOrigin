namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    internal record SegmentFileKey(string Namespace, string Topic, BucketSize BucketSize, DateTime SegmentFileDate)
    {
        public override string ToString()
        {
            return $"({Namespace}/{Topic}: {BucketSize} @{SegmentFileDate})";
        }
    }
}
