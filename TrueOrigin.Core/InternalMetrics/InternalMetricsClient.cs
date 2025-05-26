using System.Collections.Concurrent;

namespace TrueOrigin.Core.InternalMetrics
{
    internal class InternalMetricsClient : IMetricsClient
    {
        private readonly ConcurrentQueue<(MetricsKey, long)> queue;
        private readonly AutoResetEvent workPublishedEvent;

        public InternalMetricsClient(ConcurrentQueue<(MetricsKey, long)> queue, AutoResetEvent workPublishedEvent)
        {
            this.queue = queue;
            this.workPublishedEvent = workPublishedEvent;
        }

        //public void Emit(string topic, long value, params (string Label, string Value)[] Dimensions)
        //{
        //    var builder = new List<string>();
        //    foreach((var label, var dim) in Dimensions)
        //    {
        //        builder.Append($"{label}:{dim}");
        //    }

        //    var dimensions = string.Join(";", builder);
        //    Emit(topic, value, dimensions);
        //}

        public void Emit(string topic, string instance, string type, long value)
        {
            // TODO Get key from object pool
            var key = new MetricsKey(topic, instance, type);
            queue.Enqueue((key, value));

            workPublishedEvent.Set();
        }

        //public void Emit(string topic, long value, string dimensions)
        //{
        //    var key = new MetricsKey(topic, dimensions);
        //    queue.Enqueue((key, value));

        //    workPublishedEvent.Set();
        //}

        //public void EmitWithRetention(string topic, long value, string dimensions)
        //{
        //    Emit(topic, value, string.Intern(dimensions));
        //}
    }
}
