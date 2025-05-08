using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.DataStore.Cache
{
    internal class TopicCache : IInitializable
    {
        private readonly ICatalogService catalogService;
        private readonly ILogger logger;
        private readonly WriteThroughCache<TopicEntry, (string Namespace, string Topic)> cache;

        public TopicCache(ICatalogService catalogService, ILogger logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;

            cache = new("Topic", CreateTopicEntry, TransformEntryToValue, GetAllTopics, logger);
        }

        public async Task<long> GetId(string @namespace, string topic, CancellationToken cancellationToken)
        {
            return await cache.GetId((@namespace, topic), cancellationToken);
        }

        public Task<(string Namespace, string Topic)> GetValue(long id, CancellationToken cancellationToken)
        {
            return cache.GetValue(id, cancellationToken);
        }

        private async Task<TopicEntry> CreateTopicEntry((string, string) key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating new topic entry: {key}", cancellationToken);

            (var @namespace, var topic) = key;
            var topicEntry = await catalogService.CreateTopic(@namespace, topic, cancellationToken);
            return topicEntry;
        }

        private (string, string) TransformEntryToValue(TopicEntry topicEntry)
        {
            return (topicEntry.Namespace, topicEntry.Topic);
        }

        private async Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            return await catalogService.GetAllTopics(cancellationToken);
        }

        async Task IInitializable.InitAsync(CancellationToken cancellationToken)
        {
            await cache.InitAsync(cancellationToken);
        }
    }
}
