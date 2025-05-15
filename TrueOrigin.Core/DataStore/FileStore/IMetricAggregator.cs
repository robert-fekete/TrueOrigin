namespace TrueOrigin.Core.DataStore.FileStore
{
    internal interface IMetricAggregator : IFinalizable
    {
        Task Aggregate(DateTime bucketStart, long metricDefinitionId, long value, CancellationToken cancellationToken);
        Task InitAsync(CancellationToken cancellationToken);
        void Seal();
        void Dispose();
    }
}