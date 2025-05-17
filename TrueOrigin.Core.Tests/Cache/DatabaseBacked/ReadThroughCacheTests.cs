using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.Core.Cache.DatabaseBacked;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.Core.Tests.Cache.DatabaseBacked
{
    [TestClass()]
    public class ReadThroughCacheTests
    {
        private ReadThroughCache<long, TestCacheEntry, char> CreateCache(Func<long, CancellationToken, Task<TestCacheEntry?>> readEntry = null,
                                                                      Func<CancellationToken, Task<IEnumerable<TestCacheEntry>>> getAll = null)
        {
            var logger = new Mock<ILogger>();

            return new ReadThroughCache<long, TestCacheEntry, char>(
                "test",
                getAll ?? (_ => Task.FromResult<IEnumerable<TestCacheEntry>>(Array.Empty<TestCacheEntry>())),
                readEntry ?? ((id, ct) => Task.FromResult<TestCacheEntry?>(new TestCacheEntry(id, 'a'))),
                entry => entry.Id,
                entry => entry.Value,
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
                var value = await cache.GetValue(e.Id, CancellationToken.None);
                Assert.AreEqual(e.Value, value);
            }
        }

        [TestMethod()]
        public async Task GetId_MissingEntry_TriggersReadEntry()
        {
            var callNumber = 0;
            var index = 0;
            var expectedValues = new char[]
            {
                'a', 'b'
            };
            var cache = CreateCache(readEntry: (id, ct) =>
                            {
                                callNumber++;
                                return Task.FromResult<TestCacheEntry?>(new TestCacheEntry(id, expectedValues[index++]));
                            });

            var value = await cache.GetValue(42, CancellationToken.None);
            Assert.AreEqual('a', value);
            Assert.AreEqual(1, callNumber);

            var value2 = await cache.GetValue(42, CancellationToken.None);
            Assert.AreEqual('a', value2);
            Assert.AreEqual(1, callNumber); // Second query should be served from the cache
        }

        [TestMethod()]
        public async Task GetValue_MissingId_StillMissing_Throws()
        {
            var cache = CreateCache(readEntry: (id, ct) => Task.FromResult<TestCacheEntry?>(null));
            await AssertUtils.ThrowsException<EntryNotFoundException>(() => cache.GetValue(999, CancellationToken.None), ex =>
            {
                var expectedPrefix = "Entry with ID 999 is not in the DB";
                Assert.AreEqual(expectedPrefix, ex.Message.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod()]
        public async Task GetValue_ForcedReload_PreservesExistingCache()
        {
            var entriesBefore = new[]
            {
                new TestCacheEntry(1, 'a')
            };

            var entriesAfter = new[]
            {
                new TestCacheEntry(1, 'a'),
                new TestCacheEntry(2, 'b')
            };

            var readSingleCounter = 0;
            var getAllCounter = 0;

            var cache = CreateCache(readEntry: (id, _) =>
            {
                Interlocked.Increment(ref readSingleCounter);
                return Task.FromResult<TestCacheEntry?>(entriesAfter[1]);
            }, getAll: _ =>
            {
                if (Interlocked.Increment(ref getAllCounter) == 1)
                    return Task.FromResult<IEnumerable<TestCacheEntry>>(entriesBefore);
                else
                    return Task.FromResult<IEnumerable<TestCacheEntry>>(entriesAfter);
            });

            await cache.InitAsync(CancellationToken.None);

            // triggers a reload of single entry
            var val = await cache.GetValue(2, CancellationToken.None);

            Assert.AreEqual('b', val);

            // should still find old entry
            var val2 = await cache.GetValue(1, CancellationToken.None);
            Assert.AreEqual('a', val2);

            Assert.AreEqual(1, getAllCounter);
            Assert.AreEqual(1, readSingleCounter);
        }

        [TestMethod()]
        public async Task GetValue_Synchronized_ReloadsOnce()
        {
            var callCount = 0;
            var start = new ManualResetEventSlim();

            var cache = CreateCache(readEntry: async (id, _) =>
                            {
                                Interlocked.Increment(ref callCount);
                                await Task.Delay(50);
                                return new TestCacheEntry(id, 's');
                            });

            var tasks = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
            {
                start.Wait();
                return await cache.GetValue(123, CancellationToken.None);
            })).ToList();

            start.Set();
            var results = await Task.WhenAll(tasks);

            Assert.IsTrue(results.All(val => val.Equals('s')));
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