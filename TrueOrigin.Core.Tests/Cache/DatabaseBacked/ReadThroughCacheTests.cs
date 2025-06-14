using Common.Primitives.Log;
using Common.Test.Asserts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Org.BouncyCastle.Asn1.X509;
using TrueOrigin.Core.Cache.DatabaseBacked;

namespace TrueOrigin.Core.Tests.Cache.DatabaseBacked
{
    [TestClass()]
    public class ReadThroughCacheTests
    {
        private ReadThroughCache<long, TestCacheEntry, char> CreateCache(Func<long, CancellationToken, Task<TestCacheEntry?>> readEntry = null,
                                                                      Func<CancellationToken, Task<IEnumerable<TestCacheEntry>>> getAll = null,
                                                                      Action logInfo = null)
        {
            var logger = new Mock<ILogger>();
            if (logInfo is not null)
            {
                logger.Setup(l => l.LogInfoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Callback(logInfo);
            }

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
            await ExceptionAssert.ThrowsException<EntryNotFoundException>(() => cache.GetValue(999, CancellationToken.None), ex =>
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

        [TestMethod()]
        public async Task GetValue_RecreatesValue_WhenFirstWasCancelled()
        {
            var endDelay = new AutoResetEvent(false);
            var callCount = 0;
            var index = 0;
            var expectedValues = new char[]
            {
                'a', 'b'
            };
            var cache = CreateCache(readEntry: async (id, ct) =>
            {
                await Task.Yield(); // Need to give control back, so we don't wait here
                endDelay.WaitOne();
                var value = await Task.Run(() => new TestCacheEntry(id, expectedValues[index++]), ct);
                Interlocked.Increment(ref callCount);
                return value;
            });

            // This block of code creates a failed (cancelled) task in the cache
            using (var cts = new CancellationTokenSource())
            {
                var task = cache.GetValue(42, cts.Token); // Gets blocked on endDelay
                cts.Cancel();                             // Cancels the token
                endDelay.Set();                           // Let the task finish
                bool operationWasCancelled = false;
                try
                {
                    await task;                           // Awaiting to make sure it is finished
                }
                catch (OperationCanceledException)
                {
                    operationWasCancelled = true;
                }
                Assert.IsTrue(operationWasCancelled, "First operation wasn't cancelled");
                Assert.IsTrue(callCount == 0, "First operation called the task factory");
            }

            var task2 = cache.GetValue(42, CancellationToken.None);
            endDelay.Set();
            var value = await task2;
            Assert.AreEqual('a', value);
            Assert.AreEqual(1, callCount); // Second query should recreate the entry
        }

        [TestMethod()]
        public async Task GetValue_Synchronized_ReloadsOnce_WhenInitialTaskWasCancelled()
        {
            var callCount = 0;
            var passFirstLogInfo = new ManualResetEventSlim();
            var passSecondLogInfo = new ManualResetEventSlim();
            var endDelay = new ManualResetEventSlim(false);
            var pastFirstLogInfo = false;

            // Get single entry will wait, so we can cancel the task. 
            // All subsequent runs will find the endDelay set, so they don't get blocked
            var cache = CreateCache(readEntry: async (id, ct) =>
            {
                await Task.Yield(); // Need to give control back, so we don't wait here
                endDelay.Wait();
                var value = await Task.Run(() => new TestCacheEntry(id, 'a'), ct);
                Interlocked.Increment(ref callCount);
                return value;
            }, logInfo: async () =>
            {
                // First run (the one creating the cancelled task) doesn't need to wait
                if (endDelay.IsSet)
                {
                    await Task.Yield();
                    var e = pastFirstLogInfo ? passSecondLogInfo : passFirstLogInfo;
                    e.Wait();
                }
            });

            // This block of code creates a failed (cancelled) task in the cache
            using (var cts = new CancellationTokenSource())
            {
                var task = cache.GetValue(42, cts.Token); // Gets blocked on endDelay
                cts.Cancel();                             // Cancels the token
                endDelay.Set();                           // Let the task finish
                bool operationWasCancelled = false;
                try
                {
                    await task;                           // Awaiting to make sure it is finished
                }
                catch (OperationCanceledException)
                {
                    operationWasCancelled = true;
                }
                Assert.IsTrue(operationWasCancelled, "First operation wasn't cancelled");
                Assert.IsTrue(callCount == 0, "First operation called the task factory");
            }

            var tasks = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
            {
                return await cache.GetValue(123, CancellationToken.None);
            })).ToList();

            await Task.Delay(200);
            passFirstLogInfo.Set();       // This let's the two tasks create the lazy task and trying to update the cache
            pastFirstLogInfo = true;
            await Task.Delay(200);        // This let's the two tasks finish. 
            passSecondLogInfo.Set();

            var results = await Task.WhenAll(tasks);

            Assert.IsTrue(results.All(val => val.Equals('a')));
            Assert.AreEqual(1, callCount); // Task factory should only have been called once, thanks to the Lazy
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