using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.Cache.DatabaseBacked;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.Catalog.Cache
{
    internal class MetricDefinitionCache : IInitializable
    {
        private readonly ICatalogService catalogService;
        private readonly ILogger logger;
        private readonly ReadThroughCache<long, MetricDefinitionEntry, (long, string, string)> idToValueCache;
        private readonly WriteThroughCache<(long, string, string), MetricDefinitionEntry, long> valueToIdCache;

        public MetricDefinitionCache(ICatalogService catalogService, ILogger logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;

            valueToIdCache = new WriteThroughCache<(long, string, string), MetricDefinitionEntry, long>("Metric definition",
                                                                                                        GetAllMetricDefinitions,
                                                                                                        CreateMetricDefinitionEntry,
                                                                                                        GetValue,
                                                                                                        GetId,
                                                                                                        logger);
            idToValueCache = new ReadThroughCache<long, MetricDefinitionEntry, (long, string, string)>("Metric definition",
                                                                                                       GetAllMetricDefinitions,
                                                                                                       GetSingleMetricDefinition,
                                                                                                       GetId,
                                                                                                       GetValue,
                                                                                                       logger);
        }

        public async Task<long> GetId(long topicId, string instance, string type, CancellationToken cancellationToken)
        {
            return await valueToIdCache.GetValue((topicId, instance, type), cancellationToken);
        }

        public Task<(long TopicId, string Instance, string Type)> GetValue(long id, CancellationToken cancellationToken)
        {
            return idToValueCache.GetValue(id, cancellationToken);
        }

        private async Task<MetricDefinitionEntry> CreateMetricDefinitionEntry((long, string, string) key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating new metric definition entry: {key}", cancellationToken);

            (var topicId, var instance, var type) = key;
            var metricDefinitionEntry = await catalogService.CreateMetricDefinition(topicId, instance, type, cancellationToken);
            return metricDefinitionEntry;
        }

        private long GetId(MetricDefinitionEntry entry)
        {
            return entry.Id;
        }

        private (long, string, string) GetValue(MetricDefinitionEntry metriDefinition)
        {
            return (metriDefinition.TopicId, metriDefinition.Instance, metriDefinition.Type);
        }

        private async Task<IEnumerable<MetricDefinitionEntry>> GetAllMetricDefinitions(CancellationToken cancellationToken)
        {
            return await catalogService.GetAllMetricDefinitions(cancellationToken);
        }

        private async Task<MetricDefinitionEntry?> GetSingleMetricDefinition(long id, CancellationToken cancellationToken)
        {
            return await catalogService.GetMetricDefinition(id, cancellationToken);
        }

        async Task IInitializable.InitAsync(CancellationToken cancellationToken)
        {
            await valueToIdCache.InitAsync(cancellationToken);
            await idToValueCache.InitAsync(cancellationToken);
        }
    }
}
