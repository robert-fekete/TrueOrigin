using System;
using System.Collections.Concurrent;
using System.Threading;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Client.Publishing;
using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.Client
{
    internal class MetricsClient : IMetricsClient
    {
        private readonly MetricsConfig config;
        private readonly ConcurrentQueue<MetricDataBuilder> queue;
        private readonly AutoResetEvent workPublished;
        private readonly MetricsBuilderObjectPool objectPool;

        public MetricsClient(MetricsConfig config,
                             ConcurrentQueue<MetricDataBuilder> queue,
                             AutoResetEvent workPublished,
                             MetricsBuilderObjectPool objectPool)
        {
            this.config = config;
            this.queue = queue;
            this.workPublished = workPublished;
            this.objectPool = objectPool;
        }

        public void Emit(string @namespace, string topic, string instance, string type, long value)
        {
            var builder = objectPool.Rent();
            builder.Reset(DateTime.UtcNow, value, @namespace, topic, ("instance", instance), ("type", type));
            queue.Enqueue(builder);
            workPublished.Set();
        }

        public void Emit(string topic, string instance, string type, long value)
        {
            Emit(config.DefaultNamespace, topic, instance, type, value);
        }
    }
}
