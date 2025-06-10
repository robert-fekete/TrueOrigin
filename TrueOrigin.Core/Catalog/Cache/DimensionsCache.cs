using Common.Primitives.Initializable;
using Common.Primitives.Log;
using TrueOrigin.Core.Cache.DatabaseBacked;

namespace TrueOrigin.Core.Catalog.Cache
{
    internal class DimensionsCache : IInitializable
    {
        private readonly ICatalogService catalogService;
        private readonly ILogger logger;
        private readonly ReadThroughCache<long, DimensionsEntry, (long, string)> idToValueCache;
        private readonly WriteThroughCache<(long, string), DimensionsEntry, long> valueToIdCache;

        public DimensionsCache(ICatalogService catalogService, ILogger logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;

            valueToIdCache = new WriteThroughCache<(long, string), DimensionsEntry, long>("Dimensions",
                                                                                          GetAllDimensions,
                                                                                          CreateDimensionsEntry,
                                                                                          GetValue,
                                                                                          GetId,
                                                                                          logger);
            idToValueCache = new ReadThroughCache<long, DimensionsEntry, (long, string)>("Dimensions",
                                                                                          GetAllDimensions,
                                                                                          GetSingleDimensions,
                                                                                          GetId,
                                                                                          GetValue,
                                                                                          logger);
        }

        public async Task<long> GetId(long topicId, string dimensions, CancellationToken cancellationToken)
        {
            return await valueToIdCache.GetValue((topicId, dimensions), cancellationToken);
        }

        public async Task<(long TopicId, string Dimensions)> GetValue(long id, CancellationToken cancellationToken)
        {
            (var topicId, var dimensions) = await idToValueCache.GetValue(id, cancellationToken);
            var dimensionsOverride = string.IsNullOrEmpty(dimensions) ? "(default)" : dimensions;

            return (topicId, dimensionsOverride);
        }

        private async Task<DimensionsEntry> CreateDimensionsEntry((long, string) key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Creating new metric dimensions entry: {key}", cancellationToken);

            (var topicId, var dimensions) = key;
            var dimensionsEntry = await catalogService.CreateDimensions(topicId, dimensions, cancellationToken);
            return dimensionsEntry;
        }

        private long GetId(DimensionsEntry entry)
        {
            return entry.Id;
        }

        private (long, string) GetValue(DimensionsEntry dimensions)
        {
            return (dimensions.TopicId, dimensions.Dimensions);
        }

        private async Task<IEnumerable<DimensionsEntry>> GetAllDimensions(CancellationToken cancellationToken)
        {
            return await catalogService.GetAllDimensions(cancellationToken);
        }

        private async Task<DimensionsEntry?> GetSingleDimensions(long id, CancellationToken cancellationToken)
        {
            return await catalogService.GetDimensions(id, cancellationToken);
        }

        async Task IInitializable.InitAsync(CancellationToken cancellationToken)
        {
            await valueToIdCache.InitAsync(cancellationToken);
            await idToValueCache.InitAsync(cancellationToken);
        }
    }
}
