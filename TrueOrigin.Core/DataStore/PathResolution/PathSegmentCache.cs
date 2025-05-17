using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System.IO;
using TrueOrigin.Core.Cache.DatabaseBacked;

namespace TrueOrigin.Core.DataStore.PathResolution
{
    internal class PathSegmentCache : IInitializable
    {
        private readonly IPathSegmentService segmentService;
        private readonly ILogger logger;
        private readonly WriteThroughCache<(string, string), PathSegmentEntry, string> segmentCache;
        public PathSegmentCache(IPathSegmentService segmentService, ILogger logger)
        {
            this.segmentService = segmentService;
            this.logger = logger;

            segmentCache = new WriteThroughCache<(string, string), PathSegmentEntry, string>("Path Segment",
                                                                                             GetAllSegments,
                                                                                             CreateSegmentEntry,
                                                                                             GetKey,
                                                                                             GetValue,
                                                                                             logger);
        }

        public async Task<string> GetSegment(string @namespace, string topic, CancellationToken cancellationToken)
        {
            return await segmentCache.GetValue((@namespace, topic), cancellationToken);
        }

        private (string, string) GetKey(PathSegmentEntry entry)
        {
            return (entry.Namespace, entry.Topic);
        }

        private string GetValue(PathSegmentEntry entry)
        {
            return entry.Segment;
        }

        private async Task<IEnumerable<PathSegmentEntry>> GetAllSegments(CancellationToken cancellation)
        {
            return await segmentService.GetAllPathSegments(cancellation);
        }

        private async Task<PathSegmentEntry> CreateSegmentEntry((string, string) key, CancellationToken cancellationToken)
        {
            (var @namespace, var topic) = key;
            var normalizedNamespace = Normalize(@namespace);
            var normalizedTopic = Normalize(topic);
            var segment = Path.Join(normalizedNamespace, normalizedTopic);

            await logger.LogInfoAsync($"Creating path segment in DB: {(@namespace, topic)}:{segment}", cancellationToken);
            var segmentEntry = await segmentService.CreatePathSegment(@namespace, topic, segment, cancellationToken);
            return segmentEntry;
        }

        private string Normalize(string value)
        {
            var normalized = value.Replace(' ', '_');
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                if (normalized.Contains(c))
                {
                    normalized = normalized.Replace(c, '_');
                }
            }
            foreach (var c in Path.GetInvalidPathChars())
            {
                if (normalized.Contains(c))
                {
                    normalized = normalized.Replace(c, '_');
                }
            }

            return normalized.Trim('_');
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            await segmentCache.InitAsync(cancellationToken);
        }
    }
}
