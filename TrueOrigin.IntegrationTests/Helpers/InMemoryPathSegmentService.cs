using TrueOrigin.Core.DataStore.PathResolution;

namespace TrueOrigin.IntegrationTests.Helpers
{
    internal class InMemoryPathSegmentService : IPathSegmentService
    {
        private readonly Dictionary<(string, string), PathSegmentEntry> cache = new();

        public Task<PathSegmentEntry> CreatePathSegment(string @namespace, string topic, string segment, CancellationToken cancellation)
        {
            var entry = new PathSegmentEntry(1, @namespace, topic, segment);
            cache[(@namespace, topic)] = entry;

            return Task.FromResult(entry);
        }

        public Task<IEnumerable<PathSegmentEntry>> GetAllPathSegments(CancellationToken cancellation)
        {
            return Task.FromResult<IEnumerable<PathSegmentEntry>>(cache.Values);
        }
    }
}
