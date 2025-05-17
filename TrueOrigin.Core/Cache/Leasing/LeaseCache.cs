using Common.Core.Utils;
using Common.Primitives.Log;
using System.Collections.Concurrent;

namespace TrueOrigin.Core.Cache.Leasing
{
    /// <summary>
    /// LeaseCache guarantees the following properties
    /// 1. Self-clean up: Resources clean up after themselves when the last lease is released (ReferenceCounted)
    /// 2. Never used after disposal: No new lease is given after disposal (ReferenceCounted)
    /// 3. Only one is created: Only one of instance of the resource is created (Lazy + Task)
    /// 4. All threads share the same instance
    /// 5. Instances are periodically evicted: Timer evicts the instance after TTL is over
    /// 6. Thread-safe: ConcurrentDictionary makes sure accessing the values is thread-safe
    /// </summary>
    internal class LeaseCache<TKey, TValue> : IDisposable
        where TKey : notnull
        where TValue : IDisposable
    {
        private readonly TimeSpan timeToLive;
        private readonly Func<TKey, CancellationToken, Task<TValue>> valueFactory;
        private readonly ILogger logger;
        private readonly ConcurrentDictionary<TKey, CacheEntry<Lazy<Task<ReferenceCounted<TValue>>>>> cache = new();

        private Timer timer;

        private volatile bool isDisposed;

        public LeaseCache(TimeSpan timeToLive, Func<TKey, CancellationToken, Task<TValue>> valueFactory, ILogger logger)
            : this(timeToLive, TimeSpan.FromMinutes(5), valueFactory, logger)
        { }

        public LeaseCache(TimeSpan timeToLive, TimeSpan cleanupInterval, Func<TKey, CancellationToken, Task<TValue>> valueFactory, ILogger logger)
        {
            this.timeToLive = timeToLive;
            this.valueFactory = valueFactory;
            this.logger = logger;

            timer = new Timer(Cleanup, null, cleanupInterval, cleanupInterval);
        }

        public async Task<Optional<ReferenceCounted<TValue>.Lease>> TryGetItem(TKey key, CancellationToken cancellationToken)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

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

            // Already disposed - Let's wait for the logs, but this code should never be hit
            await logger.LogWarningAsync($"Couldn't get lease from {refCounted.GetType().Name} for key {key}. It was disposed.", cancellationToken);
            await logger.LogTraceAsync($"Trying to remove disposed object from cache", cancellationToken);
            if (!cache.TryRemove(key, out _))
            {
                await logger.LogWarningAsync($"Couldn't remove {key} from cache. Already removed?", cancellationToken);
            }

            return Optional.Empty<ReferenceCounted<TValue>.Lease>();
        }

        private void MarkAllForDisposal()
        {
            foreach (var entry in cache.Values)
            {
                DisposeValue(entry.Item.Value);
            }
        }

        private void DisposeValue(Task<ReferenceCounted<TValue>> value)
        {
            if (value.IsCompletedSuccessfully)
            {
                value.Result.MarkForDisposal();
            }
        }

        private void Cleanup(object? state)
        {
            var expired = new List<KeyValuePair<TKey, CacheEntry<Lazy<Task<ReferenceCounted<TValue>>>>>>();
            foreach (var kvp in cache)
            {
                if (kvp.Value.IsExpired())
                {
                    expired.Add(kvp);
                }
            }

            foreach (var kvp in expired)
            {
                if (cache.TryRemove(kvp))
                {
                    DisposeValue(kvp.Value.Item.Value);
                }
            }
        }

        private async Task<ReferenceCounted<TValue>> CreateReferenceCountedValue(TKey key, CancellationToken cancellationToken)
        {
            var value = await valueFactory(key, cancellationToken);
            return new ReferenceCounted<TValue>(value);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            Interlocked.Exchange(ref timer, null!)?.Dispose();
            MarkAllForDisposal();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
