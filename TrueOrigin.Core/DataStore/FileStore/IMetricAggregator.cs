namespace TrueOrigin.Core.DataStore.FileStore
{
    internal interface IMetricAggregator
    {
        Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken);
        Task InitAsync(CancellationToken cancellationToken);
        Task Seal(CancellationToken cancellationToken);
        void Dispose();
    }
}