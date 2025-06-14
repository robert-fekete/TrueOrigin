using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Common.Test.Asserts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.Core.Cache.DatabaseBacked;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.Catalog.Cache;

namespace TrueOrigin.Core.Tests.Catalog.Cache
{
    [TestClass]
    public class TopicCacheTests
    {
        [TestMethod]
        public async Task GetId_ShouldCreateEntry_WhenEntryDoesntExistInCacheAsync()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedNamespace = "Test Namespace";
            var expectedTopic = "Test Topic";
            catalogService.Setup(c => c.CreateTopic(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<string, string, CancellationToken>((ns, topic, ct) => Task.FromResult(new TopicEntry(expectedId, ns, topic, false)));

            var sut = new TopicCache(catalogService.Object, logger.Object);
            var id = await sut.GetId(expectedNamespace, expectedTopic, CancellationToken.None);

            Assert.AreEqual(expectedId, id);
            catalogService.Verify(c => c.CreateTopic(It.Is<string>(s => s == expectedNamespace), It.Is<string>(s => s == expectedTopic), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetId_ShouldPopulateCache_WhenEntryDidntExist()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedNamespace = "Test Namespace";
            var expectedTopic = "Test Topic";
            catalogService.Setup(c => c.CreateTopic(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<string, string, CancellationToken>((ns, topic, ct) => Task.FromResult(new TopicEntry(expectedId, ns, topic, false)));

            var sut = new TopicCache(catalogService.Object, logger.Object);
            var id = await sut.GetId(expectedNamespace, expectedTopic, CancellationToken.None);
            var id2 = await sut.GetId(expectedNamespace, expectedTopic, CancellationToken.None);

            catalogService.Verify(c => c.GetAllTopics(It.IsAny<CancellationToken>()), Times.Never());
            catalogService.Verify(c => c.CreateTopic(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetValue_ShouldPrefetchValues_WhenCacheMiss()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedNamespace = "Test Namespace";
            var expectedTopic = "Test Topic";
            catalogService.Setup(c => c.GetTopic(It.IsAny<long>(), It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult<TopicEntry?>(new TopicEntry(expectedId, expectedNamespace, expectedTopic, false)));

            var sut = new TopicCache(catalogService.Object, logger.Object);
            (var actualNamespace, var actualTopic) = await sut.GetValue(expectedId, CancellationToken.None);

            Assert.AreEqual(expectedNamespace, actualNamespace);
            Assert.AreEqual(expectedTopic, actualTopic);
            catalogService.Verify(c => c.GetTopic(It.Is<long>(l => l == expectedId), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetValue_ShouldThrowException_WhenCacheMissAfterCacheReload()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            catalogService.Setup(c => c.GetTopic(It.Is<long>(l => l == 42), It.IsAny<CancellationToken>())).Returns(async () => { await Task.Delay(1000); return null; });

            var sut = new TopicCache(catalogService.Object, logger.Object);
            await ExceptionAssert.ThrowsException<EntryNotFoundException>(async () => await sut.GetValue(42L, CancellationToken.None), ex =>
            {
                Assert.AreEqual("Entry with ID 42 is not in the DB", ex.Message);
            });
            catalogService.Verify(c => c.GetTopic(It.Is<long>(l => l == 42), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task InitAsync_ShouldPopulateCacheWithExistingRecords()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedNamespace = "Test Namespace";
            var expectedTopic = "Test Topic";
            catalogService.Setup(c => c.GetAllTopics(It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult<IEnumerable<TopicEntry>>(new[] { new TopicEntry(expectedId, expectedNamespace, expectedTopic, false) }));

            var sut = new TopicCache(catalogService.Object, logger.Object);
            var initializable = sut as IInitializable;
            await initializable.InitAsync(CancellationToken.None);
            catalogService.Verify(c => c.GetAllTopics(It.IsAny<CancellationToken>()), Times.Exactly(2)); // This happens twice as both caches loads all records

            (var actualNamespace, var actualTopic) = await sut.GetValue(expectedId, CancellationToken.None);

            Assert.AreEqual(expectedNamespace, actualNamespace);
            Assert.AreEqual(expectedTopic, actualTopic);
            catalogService.Verify(c => c.GetAllTopics(It.IsAny<CancellationToken>()), Times.Exactly(2)); // Asserting that it wasn't called a second time
        }
    }
}