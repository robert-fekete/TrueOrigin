namespace TrueOrigin.Core.Catalog
{
    internal record MetricDefinitionEntry(long Id, long TopicId, string Instance, string Type) : IEntry
    { }
}
