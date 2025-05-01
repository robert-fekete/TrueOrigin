namespace TrueOrigin.Client
{
    public interface IMetricsClient
    {
        void Emit(string @namespace, string topic, string instance, string type, long value);
    }
}
