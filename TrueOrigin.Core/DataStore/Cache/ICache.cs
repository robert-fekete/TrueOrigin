namespace TrueOrigin.Core.DataStore.Cache
{
    internal interface ICache<TValue> where TValue : notnull
    {
        Task<long> GetId(TValue value, CancellationToken cancellationToken);
        Task<TValue> GetValue(long id, CancellationToken cancellationToken);
    }
}