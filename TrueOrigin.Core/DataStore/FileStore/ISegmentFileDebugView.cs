namespace TrueOrigin.Core.DataStore.FileStore
{
    public interface ISegmentFileDebugView : IDisposable
    {
        IReadOnlyCollection<MetricAggregatorBuffer> GetAllDataPoints();
    }
}
