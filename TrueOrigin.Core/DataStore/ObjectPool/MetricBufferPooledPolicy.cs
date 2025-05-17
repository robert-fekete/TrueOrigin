using Microsoft.Extensions.ObjectPool;
using TrueOrigin.Core.DataStore.Serialization;

namespace TrueOrigin.Core.DataStore.ObjectPool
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
