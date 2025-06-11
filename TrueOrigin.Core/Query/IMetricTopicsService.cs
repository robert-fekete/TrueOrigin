namespace TrueOrigin.Core.Query
{
    public interface IMetricTopicsService
    {
        Task<IEnumerable<MetricTopic>> QueryAllTopics(bool onlyEnabled, CancellationToken cancellationToken);
        Task ToggleDimensionsDisabled(long id, CancellationToken cancellationToken);
        Task ToggleTopicDisabled(long id, CancellationToken cancellationToken);
    }
}