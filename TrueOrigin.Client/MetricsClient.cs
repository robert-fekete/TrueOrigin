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

        public void Emit(long value, string topic)
        {
            Emit(value, config.DefaultNamespace, topic);
        }

        public void Emit(long value, string @namespace, string topic)
        {
            var builder = objectPool.Rent();
            builder.Reset(DateTime.UtcNow, value, @namespace, topic);
            Send(builder);
        }

        public void Emit(long value, string topic, (string Label, string Value) dimension)
        {
            Emit(value, config.DefaultNamespace, topic, dimension);
        }

        public void Emit(long value, string @namespace, string topic, (string Label, string Value) dimension)
        {
            var builder = objectPool.Rent();
            builder.Reset(DateTime.UtcNow, value, @namespace, topic, dimension);
            Send(builder);
        }

        public void Emit(long value, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2)
        {
            Emit(value, config.DefaultNamespace, topic, dimension1, dimension2);
        }

        public void Emit(long value, string @namespace, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2)
        {
            var builder = objectPool.Rent();
            builder.Reset(DateTime.UtcNow, value, @namespace, topic, dimension1, dimension2);
            Send(builder);
        }

        public void Emit(long value, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2, (string Label, string Value) dimension3)
        {
            Emit(value, config.DefaultNamespace, topic, dimension1, dimension2, dimension3);
        }

        public void Emit(long value, string @namespace, string topic, (string Label, string Value) dimension1, (string Label, string Value) dimension2, (string Label, string Value) dimension3)
        {
            var builder = objectPool.Rent();
            builder.Reset(DateTime.UtcNow, value, @namespace, topic, dimension1, dimension2, dimension3);
            Send(builder);
        }

        private void Send(MetricDataBuilder builder)
        {
            queue.Enqueue(builder);
            workPublished.Set();
        }
    }
}
