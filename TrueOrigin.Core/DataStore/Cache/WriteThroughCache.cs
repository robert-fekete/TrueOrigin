using Common.Primitives.Log;
using TrueOrigin.Core.Catalog;

namespace TrueOrigin.Core.DataStore.Cache
{
    internal class WriteThroughCache<TValue, TEntry> : ICache<TValue> where TValue : notnull where TEntry : IEntry
    {
        private readonly Dictionary<TValue, long> valueToIdMap = new();
        private readonly Dictionary<long, TValue> idToValue = new();
        private readonly ReaderWriterLockSlim cacheLock = new(LockRecursionPolicy.NoRecursion);
        private readonly ILogger logger;

        private readonly string name;
        private readonly Func<TValue, CancellationToken, Task<TEntry>> createEntryCallback;
        private readonly Func<TEntry, TValue> transformEntryCallback;
        private readonly Func<CancellationToken, Task<IEnumerable<TEntry>>> getAllEntriesCallback;

        public WriteThroughCache(string name,
                                 Func<TValue, CancellationToken, Task<TEntry>> createEntryCallback,
                                 Func<TEntry, TValue> transformEntryCallback,
                                 Func<CancellationToken, Task<IEnumerable<TEntry>>> getAllEntriesCallback
                                 ILogger logger)
        {
            this.createEntryCallback = createEntryCallback;
            this.transformEntryCallback = transformEntryCallback;
            this.getAllEntriesCallback = getAllEntriesCallback;
            this.logger = logger;
        }

        public async Task<long> GetIdId(TValue value, CancellationToken cancellationToken)
        {
            cacheLock.EnterReadLock();
            try
            {
                if (!valueToIdMap.ContainsKey(value))
                {
                    await CreateEntry(value, cancellationToken);
                }

                return valueToIdMap[value];
            }
            finally
            {
                cacheLock.ExitReadLock();
            }
        }

        private async Task CreateEntry(TValue value, CancellationToken cancellationToken)
        {
            cacheLock.EnterWriteLock();
            try
            {
                if (!valueToIdMap.ContainsKey(value))
                {
                    await logger.LogDebugAsync($"Missing entry. Creating {value} in DB", cancellationToken);
                    var entry = await createEntryCallback(value, cancellationToken);
                    UpdateCache(entry);
                }
            }
            finally
            {
                cacheLock.ExitWriteLock();
            }
        }

        public async Task<TValue> GetValue(long id, CancellationToken cancellationToken)
        {
            cacheLock.EnterReadLock();
            try
            {
                if (!idToValue.ContainsKey(id))
                {
                    await ForceReloadCache(id, cancellationToken);
                }

                return idToValue[id];
            }
            finally
            {
                cacheLock.ExitReadLock();
            }
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            await logger.LogInfoAsync($"Pre-loading {name} cache from DB", cancellationToken);
            await ReloadCache(cancellationToken);
        }

        private async Task ForceReloadCache(long id, CancellationToken cancellationToken)
        {
            cacheLock.EnterWriteLock();
            try
            {
                if (!idToValue.ContainsKey(id))
                {
                    await logger.LogInfoAsync($"Cache hit in {name} cache. Forcing reload", cancellationToken);
                    await ReloadCache(cancellationToken);
                }
            }
            finally
            {
                cacheLock.ExitWriteLock();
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
