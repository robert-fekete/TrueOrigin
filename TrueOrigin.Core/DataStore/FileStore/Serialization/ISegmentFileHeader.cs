namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal interface ISegmentFileHeader
    {
        int FirstBucketOffset { get; }
        byte Version { get; }
        byte IsCommitted { get; }
        bool IsSealed { get; }
        int RecordSize { get; }
        int LastBucketOffset { get; }
        DateTime LastBucketStart { get; }
        int NumberOfRecordsInLastBucket { get; }
        int EndOfData { get; }

        void Deserialize(ReadOnlySpan<byte> buffer);
        void Serialize(Span<byte> buffer);
    }
}