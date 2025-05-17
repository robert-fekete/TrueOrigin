namespace TrueOrigin.Core.ObjectPool
{
    internal interface IObjectPool<T>
    {
        T Get();
        void Return(T obj);
    }
}
