using Common.Primitives.Log;
using Nito.AsyncEx;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.DataStore.Cache
{
    internal class WriteThroughCache<TEntry, TValue> : ICache<TValue> where TValue : notnull where TEntry : IEntry
    {
        private readonly Dictionary<TValue, long> valueToIdMap = new();
        private readonly Dictionary<long, TValue> idToValue = new();
        private readonly AsyncLock asyncLock = new AsyncLock();
        private readonly ILogger logger;

        private readonly string name;
        private readonly Func<TValue, CancellationToken, Task<TEntry>> createEntryCallback;
        private readonly Func<TEntry, TValue> transformEntryCallback;
        private readonly Func<CancellationToken, Task<IEnumerable<TEntry>>> getAllEntriesCallback;

        public WriteThroughCache(string name,
                                 Func<TValue, CancellationToken, Task<TEntry>> createEntryCallback,
                                 Func<TEntry, TValue> transformEntryCallback,
                                 Func<CancellationToken, Task<IEnumerable<TEntry>>> getAllEntriesCallback,
                                 ILogger logger)
        {
            this.name = name;
            this.createEntryCallback = createEntryCallback;
            this.transformEntryCallback = transformEntryCallback;
            this.getAllEntriesCallback = getAllEntriesCallback;
            this.logger = logger;
        }

        // TODO: Read-write lock that I used doesn't work with async-await. I replaced it with 
        // AsyncLock, but that doesn't support read/write locks. This is a read heavy cache, so 
        // we lose a lot of time taking the lock on every read even though writes are rare.
        // I should probably separate this lock into two: value-to-id and id-to-value, so 
        // these are separate concerns. 
        // This thread describes a good approach using ConcurrentDictionary<TValue, Task<long>>
        // https://github.com/StephenCleary/AsyncEx/issues/97
        // Currently, this is not possible as we try to keep both maps updated. Idea is good, 
        // but makes the implementation more difficult.
        public async Task<long> GetId(TValue value, CancellationToken cancellationToken)
        {
            using (await asyncLock.LockAsync(cancellationToken))
            {
                if (!valueToIdMap.ContainsKey(value))
                {
                    await CreateEntry(value, cancellationToken);
                }

                return valueToIdMap[value];
            }
        }

        private async Task CreateEntry(TValue value, CancellationToken cancellationToken)
        {
            if (!valueToIdMap.ContainsKey(value))
            {
                await logger.LogDebugAsync($"Missing entry. Creating {value} in DB", cancellationToken);
                var entry = await createEntryCallback(value, cancellationToken);
                UpdateCache(entry);
            }
        }

        public async Task<TValue> GetValue(long id, CancellationToken cancellationToken)
        {
            using (await asyncLock.LockAsync(cancellationToken))
            {
                if (!idToValue.ContainsKey(id))
                {
                    await ForceReloadCache(id, cancellationToken);
                    if (!idToValue.ContainsKey(id))
                    {
                        throw new EntryNotFoundException($"Entry with ID {id} is not in the DB");
                    }
                }

                return idToValue[id];
            }
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            await logger.LogInfoAsync($"Pre-loading {name} cache from DB", cancellationToken);
            await ReloadCache(cancellationToken);
        }

        private async Task ForceReloadCache(long id, CancellationToken cancellationToken)
        {
            if (!idToValue.ContainsKey(id))
            {
                await logger.LogInfoAsync($"Cache miss in {name} cache for ID {id}. For cing reload", cancellationToken);
                await ReloadCache(cancellationToken);
            }
        }

        private async Task ReloadCache(CancellationToken cancellationToken)
        {
            valueToIdMap.Clear();
            idToValue.Clear();

            await logger.LogDebugAsync($"Loading {name} cache from DB", cancellationToken);
            var topics = await getAllEntriesCallback(cancellationToken);
            foreach (var topic in topics)
            {
                UpdateCache(topic);
            }
        }

        private void UpdateCache(TEntry entry)
        {
            var value = transformEntryCallback(entry);
            valueToIdMap[(value)] = entry.Id;
            idToValue[entry.Id] = value;
        }
    }
}
