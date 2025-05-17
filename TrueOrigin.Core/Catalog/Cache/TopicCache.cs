using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.Cache.DatabaseBacked;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.Catalog.Cache
{
    internal class TopicCache : IInitializable
    {
        private readonly ICatalogService catalogService;
        private readonly ILogger logger;
        private readonly WriteThroughCache<(string, string), TopicEntry, long> valueToIdCache;
        private readonly ReadThroughCache<long, TopicEntry, (string, string)> idToValueCache;

        public TopicCache(ICatalogService catalogService, ILogger logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;

            valueToIdCache = new WriteThroughCache<(string, string), TopicEntry, long>("Topic",
                                                                                       GetAllTopics,
                                                                                       CreateTopicEntry,
                                                                                       GetValue,
                                                                                       GetId,
                                                                                       logger);
            idToValueCache = new ReadThroughCache<long, TopicEntry, (string, string)>("Topic",
                                                                                      GetAllTopics,
                                                                                      GetSingleTopic,
                                                                                      GetId,
                                                                                      GetValue,
                                                                                      logger);
        }

        public async Task<long> GetId(string @namespace, string topic, CancellationToken cancellationToken)
        {
            return await valueToIdCache.GetValue((@namespace, topic), cancellationToken);
        }

        public Task<(string Namespace, string Topic)> GetValue(long id, CancellationToken cancellationToken)
        {
            return idToValueCache.GetValue(id, cancellationToken);
        }

        private async Task<TopicEntry> CreateTopicEntry((string, string) key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating new topic entry: {key}", cancellationToken);

            (var @namespace, var topic) = key;
            var topicEntry = await catalogService.CreateTopic(@namespace, topic, cancellationToken);
            return topicEntry;
        }

        private long GetId(TopicEntry entry)
        {
            return entry.Id;
        }

        private (string, string) GetValue(TopicEntry topicEntry)
        {
            return (topicEntry.Namespace, topicEntry.Topic);
        }

        private async Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            return await catalogService.GetAllTopics(cancellationToken);
        }

        private async Task<TopicEntry?> GetSingleTopic(long id, CancellationToken cancellationToken)
        {
            return await catalogService.GetTopic(id, cancellationToken);
        }

        async Task IInitializable.InitAsync(CancellationToken cancellationToken)
        {
            await idToValueCache.InitAsync(cancellationToken);
            await valueToIdCache.InitAsync(cancellationToken);
        }
    }
}
