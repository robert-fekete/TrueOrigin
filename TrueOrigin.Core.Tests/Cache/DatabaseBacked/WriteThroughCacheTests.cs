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
                                                                      Func<CancellationToken, Task<IEnumerable<TestCacheEntry>>> getAll = null,
                                                                      Action logInfo = null)
        {
            var logger = new Mock<ILogger>();
            if (logInfo is not null)
            {
                logger.Setup(l => l.LogInfoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Callback(logInfo);
            }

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

        [TestMethod()]
        public async Task GetValue_RecreatesValue_WhenFirstWasCancelled()
        {
            var endDelay = new AutoResetEvent(false);
            var callCount = 0;
            var expectedId = 42;

            var cache = CreateCache(createEntry: async (val, ct) =>
            {
                await Task.Yield(); // Need to give control back, so we don't wait here
                endDelay.WaitOne();
                var value = await Task.Run(() => new TestCacheEntry(expectedId, val), ct);
                Interlocked.Increment(ref callCount);
                return value;
            });

            // This block of code creates a failed (cancelled) task in the cache
            using (var cts = new CancellationTokenSource())
            {
                var task = cache.GetValue('m', cts.Token); // Gets blocked on endDelay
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

            var task2 = cache.GetValue('m', CancellationToken.None);
            endDelay.Set();
            var id = await task2;
            Assert.AreEqual(42, id);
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
            var cache = CreateCache(createEntry: async (val, ct) =>
            {
                await Task.Yield(); // Need to give control back, so we don't wait here
                endDelay.Wait();
                var value = await Task.Run(() => new TestCacheEntry(42, val), ct);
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
                var task = cache.GetValue('m', cts.Token); // Gets blocked on endDelay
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
                return await cache.GetValue('m', CancellationToken.None);
            })).ToList();

            await Task.Delay(200);
            passFirstLogInfo.Set();       // This let's the two tasks create the lazy task and trying to update the cache
            pastFirstLogInfo = true;
            await Task.Delay(200);        // This let's the two tasks finish. 
            passSecondLogInfo.Set();

            var results = await Task.WhenAll(tasks);

            Assert.IsTrue(results.All(val => val.Equals(42)));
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