using Common.Primitives.Log;
using Microsoft.Extensions.ObjectPool;

namespace TrueOrigin.Core.DataStore.FileStore.ObjectPool
{
    internal class ObjectPoolWrapper<T> : IObjectPool<T> where T : class
    {
        private readonly ObjectPool<T> pool;

        private int used;

        public ObjectPoolWrapper(PooledObjectPolicy<T> policy)
        {
            pool = new DefaultObjectPool<T>(policy);
        }

        public int Used => used;

        public T Get()
        {
            Interlocked.Increment(ref used);
            return pool.Get();
        }

        public void Return(T obj)
        {
            Interlocked.Decrement(ref used);
            pool.Return(obj);
        }
    }
}
