using System;
using System.Collections.Generic;

namespace TrueOrigin.Client.Utils
{
    public class PeriodicMetricEmitter
    {
        private readonly IMetricsClient client;
        private readonly TimeSpan interval;
        private readonly List<(Func<long>, string, string, (string, string)[])> metrics = new();

        private DateTime nextReportingTime = DateTime.MinValue;

        public PeriodicMetricEmitter(IMetricsClient client, TimeSpan interval)
        {
            this.client = client;
            this.interval = interval;
        }

        public void Register(Func<long> valueCallback, string @namespace, string topic, params (string, string)[] dimensions)
        {
            metrics.Add((valueCallback, @namespace, topic, dimensions));
        }

        public void EmitIfNeeded()
        {
            if (!IsTime())
            {
                return;
            }

            EmitFullyQualifiedMetrics();

            Set();
        }

        private void EmitFullyQualifiedMetrics()
        {
            foreach ((var callback, var @namespace, var topic, var dimensions) in metrics)
            {
                if (dimensions.Length == 0)
                {
                    client.Emit(callback.Invoke(), @namespace, topic);
                }
                else if (dimensions.Length == 1)
                {
                    client.Emit(callback.Invoke(), @namespace, topic, dimensions[0]);
                }
                else if (dimensions.Length == 2)
                {
                    client.Emit(callback.Invoke(), @namespace, topic, dimensions[0], dimensions[1]);
                }
                else
                {
                    client.Emit(callback.Invoke(), @namespace, topic, dimensions[0], dimensions[1], dimensions[2]);
                }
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
