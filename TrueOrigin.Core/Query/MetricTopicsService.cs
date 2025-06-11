using Common.Primitives.Log;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.Query
{
    internal class MetricTopicsService : IMetricTopicsService
    {
        private readonly ICatalogService catalogService;
        private readonly ILogger logger;

        public MetricTopicsService(ICatalogService catalogService, ILogger logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;
        }

        public async Task ToggleTopicDisabled(long id, CancellationToken cancellationToken)
        {
            var topic = await catalogService.GetTopic(id, cancellationToken);
            if (topic is null)
            {
                await logger.LogWarningAsync($"Couldn't toggle disabled for topic {id} as it doesn't exist", cancellationToken);
                return;
            }

            await catalogService.UpdateTopicDisabled(id, !topic.IsDisabled, cancellationToken);
        }

        public async Task ToggleDimensionsDisabled(long id, CancellationToken cancellationToken)
        {
            var dimension = await catalogService.GetDimensions(id, cancellationToken);
            if (dimension is null)
            {
                await logger.LogWarningAsync($"Couldn't toggle disabled for dimensions {id} as it doesn't exist", cancellationToken);
                return;
            }

            await catalogService.UpdateDimensionDisabled(id, !dimension.IsDisabled, cancellationToken);
        }

        public async Task<IEnumerable<MetricTopic>> QueryAllTopics(bool onlyEnabled, CancellationToken cancellationToken)
        {
            var topics = await catalogService.GetAllTopics(cancellationToken);
            var dimensions = await catalogService.GetAllDimensions(cancellationToken);
            var dimensionsMap = dimensions.GroupBy(d => d.TopicId)
                                          .ToDictionary(g => g.Key, g => g.OrderBy(d => d.Dimensions));

            var result = new List<MetricTopic>();
            foreach (var topic in topics)
            {
                if (onlyEnabled && topic.IsDisabled)
                {
                    continue;
                }

                var relatedDimensions = dimensionsMap.ContainsKey(topic.Id) ? dimensionsMap[topic.Id] : Enumerable.Empty<DimensionsEntry>();
                var dimensionsDtos = relatedDimensions.Where(d => !onlyEnabled || !d.IsDisabled).Select(d => new MetricDimensions()
                {
                    Id = d.Id,
                    TopicId = d.TopicId,
                    Dimensions = string.IsNullOrEmpty(d.Dimensions) ? "(default)" : d.Dimensions,
                    Disabled = d.IsDisabled
                });

                result.Add(new MetricTopic()
                {
                    Id = topic.Id,
                    Namespace = topic.Namespace,
                    Topic = topic.Topic,
                    Dimensions = dimensionsDtos,
                    Disabled = topic.IsDisabled
                });
            }

            var sortedResult = result.OrderBy(t => t.Namespace).ThenBy(t => t.Topic);
            return sortedResult;
        }
    }
}
