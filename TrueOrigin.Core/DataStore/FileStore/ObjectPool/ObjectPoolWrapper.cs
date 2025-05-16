using Common.Primitives.Log;
using Microsoft.Extensions.ObjectPool;

namespace TrueOrigin.Core.DataStore.FileStore.ObjectPool
{
    internal class ObjectPoolWrapper<T> : IObjectPool<T> where T : class
    {
        private readonly ObjectPool<T> pool;

        private int inUse;

        public ObjectPoolWrapper(PooledObjectPolicy<T> policy)
        {
            pool = new DefaultObjectPool<T>(policy);
        }

        public int InUse => inUse;

        public T Get()
        {
            Interlocked.Increment(ref inUse);
            return pool.Get();
        }

        public void Return(T obj)
        {
            Interlocked.Decrement(ref inUse);
            pool.Return(obj);
        }
    }
}
