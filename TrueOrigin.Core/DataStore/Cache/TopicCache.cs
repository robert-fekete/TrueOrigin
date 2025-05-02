using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.DataStore.Cache
{
    internal class TopicCache : IInitializable, ICache<(string, string)>
    {
        private readonly CatalogService catalogService;
        private readonly ILogger logger;
        private readonly WriteThroughCache<(string Namespace, string Topic), TopicEntry> cache;

        public TopicCache(CatalogService catalogService, ILogger logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;

            cache = new("Topic", CreateTopicEntry, TransformEntryToValue, GetAllTopics, logger);
        }

        public async Task<long> GetIdId((string, string) value, CancellationToken cancellationToken)
        {
            return await cache.GetIdId(value, cancellationToken);
        }

        public Task<(string, string)> GetValue(long id, CancellationToken cancellationToken)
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
