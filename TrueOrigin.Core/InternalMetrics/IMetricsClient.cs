namespace TrueOrigin.Core.InternalMetrics
{
    internal interface IMetricsClient
    {
        void Emit(long value, string topic, string dimensions);
    }
}
