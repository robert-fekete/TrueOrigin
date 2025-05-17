namespace TrueOrigin.Core.Cache.DatabaseBacked
{
    internal interface ICache<TKey, TValue>
        where TKey : struct
        where TValue : notnull
    {
        Task<TValue> GetValue(TKey key, CancellationToken cancellationToken);
        Task InitAsync(CancellationToken cancellationToken);
    }
}