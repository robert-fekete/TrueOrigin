using TrueOrigin.Core.Catalog.Database.Component;

namespace TrueOrigin.Core.Catalog
{
    internal class CatalogService : ICatalogService
    {
        private readonly TopicDatabaseComponent topicDatabaseComponent;
        private readonly DimensionsComponent dimensionsComponent;

        public CatalogService(TopicDatabaseComponent topicDatabaseComponent, DimensionsComponent dimensionsComponent)
        {
            this.topicDatabaseComponent = topicDatabaseComponent;
            this.dimensionsComponent = dimensionsComponent;
        }

        public async Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken)
        {
            return await topicDatabaseComponent.CreateTopic(@namespace, topic, cancellationToken);
        }
        public async Task<TopicEntry?> GetTopic(long id, CancellationToken cancellationToken)
        {
            var items = await topicDatabaseComponent.GetTopic(id, cancellationToken);
            return items.FirstOrDefault();
        }

        public async Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            return await topicDatabaseComponent.GetAllTopics(cancellationToken);
        }

        public async Task UpdateTopicDisabled(long id, bool isDisabled, CancellationToken cancellationToken)
        {
            await topicDatabaseComponent.UpdateDisabled(id, isDisabled, cancellationToken);
        }

        public async Task<DimensionsEntry> CreateDimensions(long topicId, string dimensions, CancellationToken cancellationToken)
        {
            return await dimensionsComponent.CreateDimensions(topicId, dimensions, cancellationToken);
        }

        public async Task<DimensionsEntry?> GetDimensions(long id, CancellationToken cancellationToken)
        {
            var items = await dimensionsComponent.GetDimensions(id, cancellationToken);
            return items.FirstOrDefault();
        }

        public async Task<IEnumerable<DimensionsEntry>> GetAllDimensions(CancellationToken cancellationToken)
        {
            return await dimensionsComponent.GetAllDimensions(cancellationToken);
        }

        public async Task UpdateDimensionDisabled(long id, bool isDisabled, CancellationToken cancellationToken)
        {
            await dimensionsComponent.UpdateDisabled(id, isDisabled, cancellationToken);
        }
    }
}
