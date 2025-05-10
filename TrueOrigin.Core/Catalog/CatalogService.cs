using TrueOrigin.Core.Catalog.Database.Component;

namespace TrueOrigin.Core.Catalog
{
    internal class CatalogService : ICatalogService
    {
        private readonly TopicDatabaseComponent topicDatabaseComponent;
        private readonly MetricDefinitionDatabaseComponent metricDefinitionComponent;

        public CatalogService(TopicDatabaseComponent topicDatabaseComponent, MetricDefinitionDatabaseComponent metricDefinitionComponent)
        {
            this.topicDatabaseComponent = topicDatabaseComponent;
            this.metricDefinitionComponent = metricDefinitionComponent;
        }

        public async Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            return await topicDatabaseComponent.GetAllTopics(cancellationToken);
        }

        public async Task<TopicEntry?> GetTopic(long id, CancellationToken cancellationToken)
        {
            var items = await topicDatabaseComponent.GetTopic(id, cancellationToken);
            return items.FirstOrDefault();
        }

        public async Task<IEnumerable<MetricDefinitionEntry>> GetAllMetricDefinitions(CancellationToken cancellationToken)
        {
            return await metricDefinitionComponent.GetAllMetricDefinitions(cancellationToken);
        }

        public async Task<MetricDefinitionEntry?> GetMetricDefinition(long id, CancellationToken cancellationToken)
        {
            var items = await metricDefinitionComponent.GetMetricDefinition(id, cancellationToken);
            return items.FirstOrDefault();
        }

        public async Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken)
        {
            return await topicDatabaseComponent.CreateTopic(@namespace, topic, cancellationToken);
        }

        public async Task<MetricDefinitionEntry> CreateMetricDefinition(long topicId, string instance, string type, CancellationToken cancellationToken)
        {
            return await metricDefinitionComponent.CreateMetricDefinition(topicId, instance, type, cancellationToken);
        }
    }
}
