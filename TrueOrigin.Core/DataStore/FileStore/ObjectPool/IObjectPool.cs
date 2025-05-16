namespace TrueOrigin.Core.DataStore.FileStore.ObjectPool
{
    internal interface IObjectPool<T>
    {
        T Get();
        void Return(T obj);
    }
}
