using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.DataStore.Cache
{
    internal class MetricDefinitionCache : IInitializable, ICache<(long, string, string)>
    {
        private readonly CatalogService catalogService;
        private readonly ILogger logger;
        private readonly WriteThroughCache<(long, string, string), MetricDefinitionEntry> cache;

        public MetricDefinitionCache(CatalogService catalogService, ILogger logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;

            cache = new("Metric definition", CreateMetricDefinitionEntry, TransformEntryToValue, GetAllMetricDefinitions, logger);
        }

        public async Task<long> GetIdId((long, string, string) value, CancellationToken cancellationToken)
        {
            return await cache.GetIdId(value, cancellationToken);
        }

        public Task<(long, string, string)> GetValue(long id, CancellationToken cancellationToken)
        {
            return cache.GetValue(id, cancellationToken);
        }

        private async Task<MetricDefinitionEntry> CreateMetricDefinitionEntry((long, string, string) key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating new metric definition entry: {key}", cancellationToken);

            (var topicId, var instance, var type) = key;
            var metricDefinitionEntry = await catalogService.CreateMetricDefinition(topicId, instance, type, cancellationToken);
            return metricDefinitionEntry;
        }

        private (long, string, string) TransformEntryToValue(MetricDefinitionEntry metriDefinition)
        {
            return (metriDefinition.TopicId, metriDefinition.Instance, metriDefinition.Type);
        }

        private async Task<IEnumerable<MetricDefinitionEntry>> GetAllMetricDefinitions(CancellationToken cancellationToken)
        {
            return await catalogService.GetAllMetricDefinitions(cancellationToken);
        }

        async Task IInitializable.InitAsync(CancellationToken cancellationToken)
        {
            await cache.InitAsync(cancellationToken);
        }
    }
}
