using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TrueOrigin.Client.Utils
{
    public class PeriodicMetricEmitter
    {
        private readonly IMetricsClient client;
        private readonly TimeSpan interval;
        private readonly Dictionary<(string, string, string, string), Func<long>> fullyQualifiedMetrics = new();
        private readonly Dictionary<(string, string, string), Func<long>> partialMetrics = new();

        private DateTime nextReportingTime = DateTime.MinValue;

        public PeriodicMetricEmitter(IMetricsClient client, TimeSpan interval)
        {
            this.client = client;
            this.interval = interval;
        }

        public void Register(string @namespace, string topic, string instance, string type, Func<long> valueCallback)
        {
            fullyQualifiedMetrics[(@namespace, topic, instance, type)] = valueCallback;
        }

        public void Register(string topic, string instance, string type, Func<long> valueCallback)
        {
            partialMetrics[(topic, instance, type)] = valueCallback;
        }

        public void EmitIfNeeded()
        {
            if (!IsTime())
            {
                return;
            }

            EmitFullyQualifiedMetrics();
            EmitPartialMetrics();

            Set();
        }

        private void EmitFullyQualifiedMetrics()
        {
            foreach (var key in fullyQualifiedMetrics.Keys)
            {
                (var @namespace, var topic, var instance, var type) = key;
                client.Emit(@namespace, topic, instance, type, fullyQualifiedMetrics[key].Invoke());
            }
        }

        private void EmitPartialMetrics()
        {
            foreach (var key in partialMetrics.Keys)
            {
                (var topic, var instance, var type) = key;
                client.Emit(topic, instance, type, partialMetrics[key].Invoke());
            }
        }

        private void Set()
        {
            nextReportingTime = DateTime.UtcNow.Add(interval);
        }

        private bool IsTime()
        {
            return DateTime.UtcNow >= nextReportingTime;
        }
    }
}
