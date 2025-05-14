using System.Collections.Concurrent;
using System.Diagnostics;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Core.MetricsClient
{
    internal class AggregatingMetricsClient : IMetricsClient
    {
        private readonly ConcurrentDictionary<(string, string, string), MetricBucketBuffer> metrics = new();
        public void Emit(string topic, string instance, string type, long value)
        {
            var key = (topic, instance, type);

            var bucket = metrics.GetOrAdd(key, k => new MetricBucketBuffer());
            bucket.Aggregate(value);
        }

        public void Dump()
        {
            var sortedMetricsKeys = metrics.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2).ThenBy(k => k.Item3);
            foreach (var key in sortedMetricsKeys)
            {
                (var topic, var instance, var type) = key;
                Debug.WriteLine(key);
                Debug.WriteLine($"   {metrics[key].ToDataPoint("NS", topic, instance, type)}");
            }
        }
    }
}
