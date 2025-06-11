namespace TrueOrigin.Core.Catalog
{
    internal interface ICatalogService
    {
        Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken);
        Task<TopicEntry?> GetTopic(long id, CancellationToken cancellationToken);
        Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken);
        Task UpdateTopicDisabled(long id, bool isDisabled, CancellationToken cancellationToken);
        Task<DimensionsEntry> CreateDimensions(long topicId, string dimensions, CancellationToken cancellationToken);
        Task<DimensionsEntry?> GetDimensions(long id, CancellationToken cancellationToken);
        Task<IEnumerable<DimensionsEntry>> GetAllDimensions(CancellationToken cancellationToken);
        Task UpdateDimensionDisabled(long id, bool isDisabled, CancellationToken cancellationToken);
    }
}