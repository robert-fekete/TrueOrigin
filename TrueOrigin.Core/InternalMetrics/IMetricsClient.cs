namespace TrueOrigin.Core.InternalMetrics
{
    internal interface IMetricsClient
    {
        //void Emit(string topic, long value, params (string Label, string Value)[] Dimensions);
        //void Emit(string topic, long value, string dimensions);
        void Emit(string topic, string instance, string type, long value);
        //void EmitWithRetention(string topic, long value, string dimensions);
    }
}
