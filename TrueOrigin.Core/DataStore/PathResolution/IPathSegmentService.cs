namespace TrueOrigin.Core.DataStore.PathResolution
{
    internal interface IPathSegmentService
    {
        Task<PathSegmentEntry> CreatePathSegment(string @namespace, string topic, string segment, CancellationToken cancellation);
        Task<IEnumerable<PathSegmentEntry>> GetAllPathSegments(CancellationToken cancellation);
    }
}
