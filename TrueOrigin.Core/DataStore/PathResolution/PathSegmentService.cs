using Common.Database;
using Common.Primitives.Log;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.DataStore.PathResolution
{
    internal class PathSegmentService : IPathSegmentService
    {
        private readonly Dictionary<(string, string), PathSegmentEntry> cache = new();
        private IDatabaseComponent<MetricsDb, PathSegmentEntry> databaseComponent;
        private ILogger logger;

        public PathSegmentService(IDatabaseComponent<MetricsDb, PathSegmentEntry> databaseComponent, ILogger logger)
        {
            this.databaseComponent = databaseComponent;
            this.logger = logger;
        }

        public async Task<PathSegmentEntry> CreatePathSegment(string @namespace, string topic, string segment, CancellationToken cancellation)
        {
            var item = new PathSegmentEntry(-1, @namespace, topic, segment);
            await databaseComponent.CreateItemAsync(item, cancellation);

            return item;
        }

        public async Task<IEnumerable<PathSegmentEntry>> GetAllPathSegments(CancellationToken cancellation)
        {
            var items = await databaseComponent.GetAllItemsAsync(cancellation);
            return items;
        }
    }
}
