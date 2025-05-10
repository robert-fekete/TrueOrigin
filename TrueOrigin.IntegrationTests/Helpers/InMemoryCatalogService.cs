using TrueOrigin.Core.Catalog;

namespace TrueOrigin.IntegrationTests.Helpers
{
    internal class InMemoryCatalogService : ICatalogService
    {
        private readonly Dictionary<(string, string), TopicEntry> topics = new();
        private readonly Dictionary<(long, string, string), MetricDefinitionEntry> metridDefinitions = new();

        private long id = 0;
        public Task<MetricDefinitionEntry> CreateMetricDefinition(long topicId, string instance, string type, CancellationToken cancellationToken)
        {
            var key = (topicId, instance, type);
            if (!metridDefinitions.ContainsKey(key))
            {
                metridDefinitions[key] = new MetricDefinitionEntry(id++, topicId, instance, type);
            }

            return Task.FromResult(metridDefinitions[key]);
        }

        public Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken)
        {
            var key = (@namespace, topic);
            if (!topics.ContainsKey(key))
            {
                topics[key] = new TopicEntry(id++, @namespace, topic);
            }

            return Task.FromResult(topics[key]);
        }

        public Task<IEnumerable<MetricDefinitionEntry>> GetAllMetricDefinitions(CancellationToken cancellationToken)
        {
            return Task.FromResult<IEnumerable<MetricDefinitionEntry>>(metridDefinitions.Values);
        }

        public Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            return Task.FromResult<IEnumerable<TopicEntry>>(topics.Values);
        }

        public Task<MetricDefinitionEntry?> GetMetricDefinition(long id, CancellationToken cancellationToken)
        {
            return Task.FromResult(metridDefinitions.Where(kvp => kvp.Value.Id == id).Select(kvp => kvp.Value).FirstOrDefault());
        }

        public Task<TopicEntry?> GetTopic(long id, CancellationToken cancellationToken)
        {
            return Task.FromResult(topics.Where(kvp => kvp.Value.Id == id).Select(kvp => kvp.Value).FirstOrDefault());
        }
    }
}
