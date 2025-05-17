using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.Core.Cache.DatabaseBacked;

namespace TrueOrigin.Core.Tests.Cache.DatabaseBacked
{
    [TestClass()]
    public class WriteThroughCacheTests
    {
        private WriteThroughCache<char, TestCacheEntry, long> CreateCache(Func<char, CancellationToken, Task<TestCacheEntry>> createEntry = null,
                                                                      Func<CancellationToken, Task<IEnumerable<TestCacheEntry>>> getAll = null)
        {
            var logger = new Mock<ILogger>();

            return new WriteThroughCache<char, TestCacheEntry, long>(
                "test",
                getAll ?? (_ => Task.FromResult<IEnumerable<TestCacheEntry>>(Array.Empty<TestCacheEntry>())),
                createEntry ?? ((value, ct) => Task.FromResult(new TestCacheEntry(value.GetHashCode(), value))),
                entry => entry.Value,
                entry => entry.Id,
                logger.Object);
        }

        [TestMethod()]
        public async Task InitAsync_PopulatesCache_GetIdAndGetValueWork()
        {
            var entries = new[]
            {
                new TestCacheEntry(1, 'a'),
                new TestCacheEntry(2, 'b'),
                new TestCacheEntry(3, 'c')
            };

            var cache = CreateCache(getAll: _ => Task.FromResult<IEnumerable<TestCacheEntry>>(entries));

            await cache.InitAsync(CancellationToken.None);

            foreach (var e in entries)
            {
                var id = await cache.GetValue(e.Value, CancellationToken.None);
                Assert.AreEqual(e.Id, id);
            }
        }

        [TestMethod()]
        public async Task GetId_MissingEntry_TriggersCreateEntry()
        {
            var callNumber = 0;
            var expectedId = 42;
            var cache = CreateCache(createEntry: (val, ct) =>
                            {
                                callNumber++;
                                return Task.FromResult(new TestCacheEntry(expectedId++, val));
                            });

            var id = await cache.GetValue('m', CancellationToken.None);
            Assert.AreEqual(42, id);
            Assert.AreEqual(1, callNumber);

            var id2 = await cache.GetValue('m', CancellationToken.None);
            Assert.AreEqual(42, id2);
            Assert.AreEqual(1, callNumber); // Second query should be served from the cache
        }

        [TestMethod()]
        public async Task GetId_Synchronized_CreatesEntryOnce()
        {
            var callCount = 0;
            var start = new ManualResetEventSlim();

            var cache = CreateCache(createEntry: async (val, ct) =>
                            {
                                Interlocked.Increment(ref callCount);
                                await Task.Delay(50, ct);
                                return new TestCacheEntry(123, val);
                            });

            var tasks = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
            {
                start.Wait();
                return await cache.GetValue('s', CancellationToken.None);
            })).ToList();

            start.Set();
            var results = await Task.WhenAll(tasks);

            Assert.IsTrue(results.All(id => 123 == id));
            Assert.AreEqual(1, callCount);
        }

        private class TestCacheEntry
        {
            public TestCacheEntry(long id, char value)
            {
                Id = id;
                Value = value;
            }
            public long Id { get; }
            public char Value { get; }
        }
    }
}