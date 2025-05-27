namespace TrueOrigin.Client
{
    public interface IMetricsClient
    {
        void Emit(long value, string topic);
        void Emit(long value, string @namespace, string topic);
        void Emit(long value, string topic, (string Label, string Value) dimension);
        void Emit(long value, string @namespace, string topic, (string Label, string Value) dimension);
        void Emit(long value, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2);
        void Emit(long value, string @namespace, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2);
        void Emit(long value, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2, (string Label, string Value) dimension3);
        void Emit(long value, string @namespace, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2, (string Label, string Value) dimension3);
    }
}
