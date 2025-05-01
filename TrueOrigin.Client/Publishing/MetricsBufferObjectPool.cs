using Common.Primitives.Log;
using System.Collections.Generic;
using TrueOrigin.Core;

namespace TrueOrigin.Client.Publishing
{
    internal class MetricsBufferObjectPool
    {
        private const int STARTING_CAPACITY = 100;
        private const int INCREMENT = 100;
        private readonly Stack<MetricDataBuffer> pool = new();
        private readonly object poolLock = new();
        private readonly ILogger logger;

        public MetricsBufferObjectPool(ILogger logger)
        {
            Populate(STARTING_CAPACITY);
            this.logger = logger;
        }

        public MetricDataBuffer Rent()
        {
            lock (poolLock)
            {
                if (pool.Count == 0)
                {
                    logger.LogWarning($"Object pool is empty, increasing by {INCREMENT}");
                    Populate(INCREMENT);
                }
                return pool.Pop();
            }
        }

        public void Return(MetricDataBuffer dataPoint)
        {
            lock (poolLock)
            {
                pool.Push(dataPoint);
            }
        }

        private void Populate(int additionalCapacity)
        {
            for (int i = 0; i < additionalCapacity; i++)
            {
                pool.Push(new());
            }
        }
    }
}
