using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.Core.DataStore.FileStore.Cache.Tests
{
    [TestClass]
    public class ConcurrentCacheTests
    {
        [TestMethod]
        public async Task Test_Success()
        {
            var logger = new Mock<ILogger>();
            var value = new Mock<IDisposable>();
            Func<string, CancellationToken, Task<IDisposable>> factory = (k, ct) => Task.FromResult(value.Object);
            var cache = new ConcurrentCache<string, IDisposable>(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), factory, logger.Object);

            var actualValue = await cache.TryGetItem("a", CancellationToken.None);

            Assert.AreEqual(value.Object, actualValue.Value.Value);
        }

        [TestMethod]
        public async Task TryGetItem_ShouldOnlyCallFactoryOnce_WhenTwoThreadsCallsIt()
        {
            var valueReadyEvent = new ManualResetEventSlim(false);

            var logger = new Mock<ILogger>();
            var value1 = new Mock<IDisposable>();
            var value2 = new Mock<IDisposable>();
            var called = 0;
            Func<string, CancellationToken, Task<IDisposable>> factory = (k, ct) =>
            {
                called++;
                valueReadyEvent.Wait();
                if (called == 1)
                {
                    return Task.FromResult(value1.Object);
                }
                else
                {
                    return Task.FromResult(value2.Object);
                }
            };
            var cache = new ConcurrentCache<string, IDisposable>(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), factory, logger.Object);

            var task1 = Task.Run(async () => await cache.TryGetItem("a", CancellationToken.None));
            var task2 = Task.Run(async () => await cache.TryGetItem("a", CancellationToken.None));

            valueReadyEvent.Set();

            var lease2 = await task2;
            var lease1 = await task1;

            Assert.AreEqual(lease1.Value.Value, value1.Object);
            Assert.AreEqual(lease1.Value.Value, lease2.Value.Value);
            Assert.AreEqual(1, called);
        }

        // Not possible to trigger this code
        //[TestMethod]
        //public async Task TryGetItem_ShouldEmpty_WhenObjectIsDisposed()
        //{
        //    var logger = new Mock<ILogger>();
        //    var value = new Mock<IDisposable>();
            
        //    Func<string, CancellationToken, Task<IDisposable>> factory = (k, ct) => Task.FromResult(value.Object);
        //    var cache = new ConcurrentCache<string, IDisposable>(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(500), factory, logger.Object);

        //    var optionalLease = await cache.TryGetItem("a", CancellationToken.None);
        //    optionalLease.IfPresent(x => x.Dispose());

        //    cache.MarkAllForDisposal();
        //    var optionalLease2 = await cache.TryGetItem("a", CancellationToken.None);

        //    Assert.IsTrue(optionalLease2.IsEmpty, "Optional lease is not empty after the lease was disposed");
        //}

        [TestMethod]
        public async Task Timer_ShouldAutomaticallyCleanValueUp_WhenTimeToLiveExpired()
        {
            var disposedEvent = new AutoResetEvent(false);
            var logger = new Mock<ILogger>();
            var value = new Mock<IDisposable>();
            value.Setup(v => v.Dispose()).Callback(() => disposedEvent.Set());

            Func<string, CancellationToken, Task<IDisposable>> factory = (k, ct) => Task.FromResult(value.Object);
            var cache = new ConcurrentCache<string, IDisposable>(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(500), factory, logger.Object);

            var optionalLease = await cache.TryGetItem("a", CancellationToken.None);
            optionalLease.IfPresent(x => x.Dispose());

            var isDisposed = disposedEvent.WaitOne(TimeSpan.FromSeconds(5));

            Assert.IsTrue(isDisposed, "Disposed wasn't called on the object");
        }

        [TestMethod]
        public async Task MarkAllForDisposal_ShouldCleanValueUp()
        {
            var logger = new Mock<ILogger>();
            var value = new Mock<IDisposable>();

            Func<string, CancellationToken, Task<IDisposable>> factory = (k, ct) => Task.FromResult(value.Object);
            var cache = new ConcurrentCache<string, IDisposable>(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), factory, logger.Object);

            var optionalLease = await cache.TryGetItem("a", CancellationToken.None);
            cache.Dispose();

            // Object is not disposed yet as there is a living lease
            value.Verify(v => v.Dispose(), Times.Never());

            optionalLease.IfPresent(x => x.Dispose());

            // Object is disposed now
            value.Verify(v => v.Dispose(), Times.Once());
        }

        [TestMethod]
        public async Task TryGetItem_ShouldThrow_IfCacheIsDisposed()
        {
            var logger = new Mock<ILogger>();
            var value = new Mock<IDisposable>();
            Func<string, CancellationToken, Task<IDisposable>> factory = (k, ct) => Task.FromResult(value.Object);
            var cache = new ConcurrentCache<string, IDisposable>(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), factory, logger.Object);

            cache.Dispose();

            await AssertUtils.ThrowsException<ObjectDisposedException>(async () => await cache.TryGetItem("a", CancellationToken.None), ex =>
            {
                Assert.AreEqual("ConcurrentCache", ex.ObjectName.Substring(0, 15));
            });
        }
    }
}