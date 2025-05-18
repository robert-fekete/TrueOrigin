namespace TrueOrigin.Core.DataStore.Serialization
{
    internal interface ISegmentFileMmfReader : IDisposable
    {
        string FilePath { get; }
        long Length { get; }

        bool IsIndexOutOfFile(int endIndex);
        IEnumerable<MetricBucketBuffer> ReadBuckets(int startIndex);
        IEnumerable<DateTime> ReadBucketStartDates(int startIndex);
    }
}