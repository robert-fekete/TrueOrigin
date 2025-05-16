using Common.Core.Utils;
using Common.Primitives.Log;
using System.Collections.Concurrent;

namespace TrueOrigin.Core.DataStore.FileStore.Cache
{
    internal class ConcurrentCache<TKey, TValue>
        where TKey : notnull
        where TValue : IDisposable
    {
        private readonly TimeSpan timeToLive;
        private readonly Func<TKey, CancellationToken, Task<TValue>> valueFactory;
        private readonly ILogger logger;
        private readonly ConcurrentDictionary<TKey, CacheEntry<Lazy<Task<ReferenceCounted<TValue>>>>> cache = new();

        // TODO! Add a Timer to evict entries periodically
        public ConcurrentCache(TimeSpan timeToLive, Func<TKey, CancellationToken, Task<TValue>> valueFactory, ILogger logger)
        {
            this.timeToLive = timeToLive;
            this.valueFactory = valueFactory;
            this.logger = logger;
        }

        public async Task<Optional<ReferenceCounted<TValue>.Lease>> TryGetItem(TKey key, CancellationToken cancellationToken)
        {
            var entry = cache.GetOrAdd(key, k =>
            {
                var lazy = new Lazy<Task<ReferenceCounted<TValue>>>(() => CreateReferenceCountedValue(k, cancellationToken), LazyThreadSafetyMode.ExecutionAndPublication);
                var entry = new CacheEntry<Lazy<Task<ReferenceCounted<TValue>>>>(lazy, timeToLive);

                return entry;
            });

            ReferenceCounted<TValue> refCounted;
            try
            {
                var lazy = entry.Item;
                refCounted = await lazy.Value;
            }
            catch
            {
                if (!cache.TryRemove(new KeyValuePair<TKey, CacheEntry<Lazy<Task<ReferenceCounted<TValue>>>>>(key, entry)))
                {
                    await logger.LogWarningAsync($"Couldn't remove item {key} from cache", cancellationToken);
                }

                throw;
            }

            if (refCounted.TryClaim(out var lease))
            {
                return Optional.Of(lease);
            }

            // Already disposed
            await logger.LogWarningAsync($"Couldn't get lease from {refCounted.GetType().Name} for key {key}. It was disposed.", cancellationToken);
            await logger.LogTraceAsync($"Trying to remove disposed object from cache", cancellationToken);
            if (!cache.TryRemove(key, out _))
            {
                await logger.LogWarningAsync($"Couldn't remove {key} from cache. Already removed?", cancellationToken);
            }

            return Optional.Empty<ReferenceCounted<TValue>.Lease>();
        }

        internal void MaskAllForDisposal()
        {
            foreach(var entry in cache.Values)
            {
                if (entry.Item.Value.IsCompletedSuccessfully)
                {
                    entry.Item.Value.Result.MarkForDisposal();
                }
            }
        }

        private async Task<ReferenceCounted<TValue>> CreateReferenceCountedValue(TKey key, CancellationToken cancellationToken)
        {
            var value = await valueFactory(key, cancellationToken);
            return new ReferenceCounted<TValue>(value);
        }
    }
}
