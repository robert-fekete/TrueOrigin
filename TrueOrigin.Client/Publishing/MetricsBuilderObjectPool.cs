using Common.Primitives.Log;
using System.Collections.Generic;
using System.Threading;
using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.Client.Publishing
{
    internal class MetricsBuilderObjectPool
    {
        private const int STARTING_CAPACITY = 10;
        private const int INCREMENT = 10;
        private readonly Stack<MetricDataBuilder> pool = new();
        private readonly object poolLock = new();
        private readonly ILogger logger;
        private volatile int size = 0;
        private volatile int returned = 0;
        private volatile int rented = 0;

        public MetricsBuilderObjectPool(ILogger logger)
        {
            Populate(STARTING_CAPACITY);
            this.logger = logger;
        }

        public MetricDataBuilder Rent()
        {
            Interlocked.Increment(ref rented);
            lock (poolLock)
            {
                if (pool.Count == 0)
                {
                    Populate(INCREMENT);
                    //logger.LogWarning($"Object pool is empty, increasing by {INCREMENT}. New size: {size}");
                }
                return pool.Pop();
            }
        }

        public void Return(MetricDataBuilder dataPoint)
        {
            Interlocked.Increment(ref returned);
            lock (poolLock)
            {
                pool.Push(dataPoint);
            }
        }

        public long ReportRented()
        {
            var value = Interlocked.Exchange(ref rented, 0);
            return value;
        }

        public long ReportReturned()
        {
            var value = Interlocked.Exchange(ref returned, 0);
            return value;
        }

        public long ReportSize()
        {
            return rented - returned;
        }

        public long ReportCapacity() => size;

        private void Populate(int additionalCapacity)
        {
            for (int i = 0; i < additionalCapacity; i++)
            {
                pool.Push(new());
            }
            size += additionalCapacity;
        }
    }
}
