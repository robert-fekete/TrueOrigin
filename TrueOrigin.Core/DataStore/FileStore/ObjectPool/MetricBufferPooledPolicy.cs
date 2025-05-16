using Microsoft.Extensions.ObjectPool;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.DataStore.FileStore.ObjectPool
{
    internal class MetricBufferPooledPolicy : PooledObjectPolicy<MetricBucketBuffer>
    {
        public override MetricBucketBuffer Create()
        {
            return new MetricBucketBuffer();
        }

        public override bool Return(MetricBucketBuffer obj)
        {
            return true;
        }
    }
}
