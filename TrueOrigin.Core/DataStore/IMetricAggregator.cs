namespace TrueOrigin.Core.DataStore
{
    internal interface IMetricAggregator : IDisposable
    {
        Task Aggregate(DateTime bucketStart, long dimensionsId, long value, CancellationToken cancellationToken);
        Task InitAsync(CancellationToken cancellationToken);
        Task Seal(CancellationToken cancellationToken);
    }
}