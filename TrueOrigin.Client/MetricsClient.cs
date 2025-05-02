using System;
using System.Collections.Concurrent;
using System.Threading;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Client.Publishing;
using TrueOrigin.Core;

namespace TrueOrigin.Client
{
    internal class MetricsClient : IMetricsClient
    {
        private readonly MetricsConfig config;
        private readonly ConcurrentQueue<MetricDataBuffer> queue;
        private readonly ManualResetEventSlim workPublished;
        private readonly MetricsBufferObjectPool objectPool;

        public MetricsClient(MetricsConfig config,
                             ConcurrentQueue<MetricDataBuffer> queue,
                             ManualResetEventSlim workPublished,
                             MetricsBufferObjectPool objectPool)
        {
            this.config = config;
            this.queue = queue;
            this.workPublished = workPublished;
            this.objectPool = objectPool;
        }

        public void Emit(string @namespace, string topic, string instance, string type, long value)
        {
            var dataPoint = objectPool.Rent();
            dataPoint.Reset(@namespace, topic, instance, type, DateTime.UtcNow, value);
            queue.Enqueue(dataPoint);
            workPublished.Set();
        }

        public void Emit(string topic, string instance, string type, long value)
        {
            Emit(config.DefaultNamespace, topic, instance, type, value);
        }
    }
}
