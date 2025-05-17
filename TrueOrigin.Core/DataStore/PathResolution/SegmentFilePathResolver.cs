using System.IO;
using TrueOrigin.Core.Configuration;

namespace TrueOrigin.Core.DataStore.PathResolution
{
    internal class SegmentFilePathResolver
    {
        private readonly MetricsStoreConfiguration config;
        private readonly PathSegmentCache cache;
        private readonly Dictionary<BucketSize, string> roots;

        public SegmentFilePathResolver(MetricsStoreConfiguration config, PathSegmentCache cache)
        {
            this.config = config;
            this.cache = cache;
            roots = new()
            {
                { BucketSize.Size1m, Path.Combine(this.config.FileStorePath, "bucket_1m") },
                { BucketSize.Size5m, Path.Combine(this.config.FileStorePath, "bucket_5m") },
                { BucketSize.Size1h, Path.Combine(this.config.FileStorePath, "bucket_1h") },
                { BucketSize.Size12h, Path.Combine(this.config.FileStorePath, "bucket_12h") },
                { BucketSize.Size1d, Path.Combine(this.config.FileStorePath, "bucket_1d") },
            };
        }

        public async Task<string> GetFolderPath(string @namespace, string topic, BucketSize bucketSize, CancellationToken cancellation)
        {
            var root = roots[bucketSize];
            var segment = await cache.GetSegment(@namespace, topic, cancellation);
            var folderPath = Path.Combine(root, segment);
            return folderPath;
        }
    }
}
