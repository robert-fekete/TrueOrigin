namespace TrueOrigin.Core.Catalog
{
    internal class CatalogService
    {
        public Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<MetricDefinitionEntry>> GetAllMetricDefinitions(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<MetricDefinitionEntry> CreateMetricDefinition(long topicId, string instance, string type, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
