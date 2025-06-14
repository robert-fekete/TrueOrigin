using Common.Primitives.Log;
using System.Collections.Concurrent;

namespace TrueOrigin.Core.Cache.DatabaseBacked
{
    internal class WriteThroughCache<TKey, TEntry, TValue> : ICache<TKey, TValue>
        where TKey : struct
        where TValue : notnull
    {
        private readonly ConcurrentDictionary<TKey, Lazy<Task<TValue>>> keyToValue = new();
        private readonly ILogger logger;

        private readonly string name;
        private readonly Func<CancellationToken, Task<IEnumerable<TEntry>>> getAllEntriesCallback;
        private readonly Func<TKey, CancellationToken, Task<TEntry>> createEntryCallback;
        private readonly Func<TEntry, TKey> getKeyCallback;
        private readonly Func<TEntry, TValue> getValueCallback;

        public WriteThroughCache(string name,
                                Func<CancellationToken, Task<IEnumerable<TEntry>>> getAllEntriesCallback,
                                 Func<TKey, CancellationToken, Task<TEntry>> createEntryCallback,
                                 Func<TEntry, TKey> getKeyCallback,
                                 Func<TEntry, TValue> getValueCallback,
                                 ILogger logger)
        {
            this.name = name;
            this.getAllEntriesCallback = getAllEntriesCallback;
            this.createEntryCallback = createEntryCallback;
            this.getKeyCallback = getKeyCallback;
            this.getValueCallback = getValueCallback;
            this.logger = logger;
        }

        public async Task<TValue> GetValue(TKey key, CancellationToken cancellationToken)
        {
            var value = keyToValue.GetOrAdd(key, k =>
            {
                return new Lazy<Task<TValue>>(() => CreateEntry(k, cancellationToken), LazyThreadSafetyMode.ExecutionAndPublication);
            });

            if (!value.Value.IsCompleted || value.Value.IsCompletedSuccessfully)
            {
                return await value.Value;
            }

            await logger.LogInfoAsync($"Previous task was cancelled for {key} in {name} write through cache. Re-creating entry", cancellationToken);
            var newValue = new Lazy<Task<TValue>>(() => CreateEntry(key, cancellationToken), LazyThreadSafetyMode.ExecutionAndPublication);
            if (keyToValue.TryUpdate(key, newValue, value))
            {
                await logger.LogInfoAsync($"Re-created entry for {key} successfully", cancellationToken);
                return await newValue.Value;
            }
            else
            {
                await logger.LogInfoAsync($"Failed to update entry for {key}. There was probably a race condition", cancellationToken);
                if (keyToValue.TryGetValue(key, out var oldNewValue))
                {
                    await logger.LogInfoAsync($"Returning entry for {key}", cancellationToken);
                    return await oldNewValue.Value;
                }
                else
                {
                    throw new InvalidOperationException($"Key {key} is not present in {name} write through cache, after failing to update a cancelled task");
                }
            }
        }

        private async Task<TValue> CreateEntry(TKey key, CancellationToken cancellationToken)
        {
            await logger.LogDebugAsync($"Cache miss in {name} write through cache for ID {key}. Creating entry", cancellationToken);
            var entry = await createEntryCallback(key, cancellationToken);
            return getValueCallback(entry);
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            await logger.LogInfoAsync($"Pre-loading {name} write through cache from DB", cancellationToken);
            await ReloadCache(cancellationToken);
        }

        private async Task ReloadCache(CancellationToken cancellationToken)
        {
            keyToValue.Clear();

            await logger.LogDebugAsync($"Loading {name} write through cache from DB", cancellationToken);
            var entries = await getAllEntriesCallback(cancellationToken);
            foreach (var entry in entries)
            {
                var key = getKeyCallback(entry);
                var value = getValueCallback(entry);
                keyToValue[key] = new Lazy<Task<TValue>>(Task.FromResult(value));
            }
        }
    }
}
