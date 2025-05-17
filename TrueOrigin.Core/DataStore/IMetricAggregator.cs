namespace TrueOrigin.Core.DataStore
{
    internal interface IMetricAggregator : IDisposable
    {
        Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken);
        Task InitAsync(CancellationToken cancellationToken);
        Task Seal(CancellationToken cancellationToken);
    }
}