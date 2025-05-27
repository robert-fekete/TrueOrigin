namespace TrueOrigin.Core.Ingestion
{
    public interface IMetricData
    {
        string Namespace { get; }
        string Topic { get; }
        (string Label, string Value)[] Dimensions { get; }
        DateTime Timestamp { get; }
        long Value { get; }
    }
}