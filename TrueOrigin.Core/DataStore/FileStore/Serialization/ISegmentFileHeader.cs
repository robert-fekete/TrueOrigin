namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal interface ISegmentFileHeader
    {
        int HeaderSize { get; }
        int RecordSize { get; }
        int LastBucketOffset { get; }
        DateTime LastBucketStart { get; }
        int NumberOfRecordsInLastBucket { get; }
        int EndOfData { get; }

        void Deserialize(ReadOnlySpan<byte> buffer);
        void Serialize(Span<byte> buffer);
    }
}