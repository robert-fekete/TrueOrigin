namespace TrueOrigin.Core.MetricsClient
{
    internal interface IMetricsClient
    {
        void Emit(string topic, string instance, string type, long value);
    }
}
