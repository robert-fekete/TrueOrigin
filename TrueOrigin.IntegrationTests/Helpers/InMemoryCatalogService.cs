using TrueOrigin.Core.Catalog;

namespace TrueOrigin.IntegrationTests.Helpers
{
    internal class InMemoryCatalogService : ICatalogService
    {
        private readonly Dictionary<(string, string), TopicEntry> topics = new();
        private readonly Dictionary<(long, string), DimensionsEntry> dimensions = new();
        private readonly bool withDelay;
        private long id = 0;

        public InMemoryCatalogService()
            :this(false)
        { }

        public InMemoryCatalogService(bool withDelay)
        {
            this.withDelay = withDelay;
        }

        public Task<DimensionsEntry> CreateDimensions(long topicId, string dimensions, CancellationToken cancellationToken)
        {
            var key = (topicId, dimensions);
            if (!this.dimensions.ContainsKey(key))
            {
                this.dimensions[key] = new DimensionsEntry(id++, topicId, dimensions, false);
            }

            return Task.FromResult(this.dimensions[key]);
        }

        public Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken)
        {
            var key = (@namespace, topic);
            if (!topics.ContainsKey(key))
            {
                topics[key] = new TopicEntry(id++, @namespace, topic, false);
            }

            return Task.FromResult(topics[key]);
        }

        public Task<IEnumerable<DimensionsEntry>> GetAllDimensions(CancellationToken cancellationToken)
        {
            return Task.FromResult<IEnumerable<DimensionsEntry>>(dimensions.Values);
        }

        public Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            return Task.FromResult<IEnumerable<TopicEntry>>(topics.Values);
        }

        public async Task<DimensionsEntry?> GetDimensions(long id, CancellationToken cancellationToken)
        {
            if (withDelay)
            {
                await Task.Delay(1000, cancellationToken);
                return await Task.Run(() =>  dimensions.Where(kvp => kvp.Value.Id == id).Select(kvp => kvp.Value).FirstOrDefault(), cancellationToken);
            }
            else
            {
                return dimensions.Where(kvp => kvp.Value.Id == id).Select(kvp => kvp.Value).FirstOrDefault();
            }
        }

        public Task<TopicEntry?> GetTopic(long id, CancellationToken cancellationToken)
        {
            return Task.FromResult(topics.Where(kvp => kvp.Value.Id == id).Select(kvp => kvp.Value).FirstOrDefault());
        }

        public Task UpdateDimensionDisabled(long id, bool isDisabled, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task UpdateTopicDisabled(long id, bool isDisabled, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
