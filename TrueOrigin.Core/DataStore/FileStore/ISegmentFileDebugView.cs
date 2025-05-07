namespace TrueOrigin.Core.DataStore.FileStore
{
    public interface ISegmentFileDebugView : IDisposable
    {
        IReadOnlyCollection<MetricAggregatorBufferV1> GetAllDataPoints();
    }
}
