namespace TrueOrigin.Core.Catalog
{
    internal interface ICatalogService
    {
        Task<MetricDefinitionEntry> CreateMetricDefinition(long topicId, string instance, string type, CancellationToken cancellationToken);
        Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken);
        Task<IEnumerable<MetricDefinitionEntry>> GetAllMetricDefinitions(CancellationToken cancellationToken);
        Task<MetricDefinitionEntry?> GetMetricDefinition(long id, CancellationToken cancellationToken);
        Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken);
        Task<TopicEntry?> GetTopic(long id, CancellationToken cancellationToken);
    }
}