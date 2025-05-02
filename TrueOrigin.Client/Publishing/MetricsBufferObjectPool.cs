using Common.Primitives.Log;
using System.Collections.Generic;
using TrueOrigin.Core;

namespace TrueOrigin.Client.Publishing
{
    internal class MetricsBufferObjectPool
    {
        private const int STARTING_CAPACITY = 1000;
        private const int INCREMENT = 1000;
        private readonly Stack<MetricDataBuffer> pool = new();
        private readonly object poolLock = new();
        private readonly ILogger logger;
        private int size = 0;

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
                    Populate(INCREMENT);
                    //logger.LogWarning($"Object pool is empty, increasing by {INCREMENT}. New size: {size}");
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
            size += additionalCapacity;
        }
    }
}
