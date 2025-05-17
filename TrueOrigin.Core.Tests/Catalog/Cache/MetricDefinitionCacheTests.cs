using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.Core.Cache.DatabaseBacked;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.Core.Tests.Catalog.Cache
{
    [TestClass]
    public class MetricDefinitionCacheTests
    {
        [TestMethod]
        public async Task GetId_ShouldCreateEntry_WhenEntryDoesntExistInCacheAsync()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedInstance = "Test Instance";
            var expectedType = "Test Type";
            catalogService.Setup(c => c.CreateMetricDefinition(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<long, string, string, CancellationToken>((topicId, instance, type, ct) => Task.FromResult(new MetricDefinitionEntry(expectedId, topicId, instance, type)));

            var sut = new MetricDefinitionCache(catalogService.Object, logger.Object);
            var id = await sut.GetId(expectedTopicId, expectedInstance, expectedType, CancellationToken.None);

            Assert.AreEqual(expectedId, id);
            catalogService.Verify(c => c.CreateMetricDefinition(It.Is<long>(l => l == expectedTopicId), It.Is<string>(s => s == expectedInstance), It.Is<string>(s => s == expectedType), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetId_ShouldPopulateCache_WhenEntryDidntExist()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedInstance = "Test Instance";
            var expectedType = "Test Type";
            catalogService.Setup(c => c.CreateMetricDefinition(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<long, string, string, CancellationToken>((topicId, instance, type, ct) => Task.FromResult(new MetricDefinitionEntry(expectedId, topicId, instance, type)));

            var sut = new MetricDefinitionCache(catalogService.Object, logger.Object);
            var id = await sut.GetId(expectedTopicId, expectedInstance, expectedType, CancellationToken.None);
            var id2 = await sut.GetId(expectedTopicId, expectedInstance, expectedType, CancellationToken.None);

            catalogService.Verify(c => c.GetAllMetricDefinitions(It.IsAny<CancellationToken>()), Times.Never());
            catalogService.Verify(c => c.CreateMetricDefinition(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetValue_ShouldPrefetchValues_WhenCacheMiss()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedInstance = "Test Instance";
            var expectedType = "Test Type";
            catalogService.Setup(c => c.GetMetricDefinition(It.IsAny<long>(), It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult<MetricDefinitionEntry?>(new MetricDefinitionEntry(expectedId, expectedTopicId, expectedInstance, expectedType)));

            var sut = new MetricDefinitionCache(catalogService.Object, logger.Object);
            (var actualTopicId, var actualInstance, var actualType) = await sut.GetValue(expectedId, CancellationToken.None);

            Assert.AreEqual(expectedTopicId, actualTopicId);
            Assert.AreEqual(expectedInstance, actualInstance);
            Assert.AreEqual(expectedType, actualType);
            catalogService.Verify(c => c.GetMetricDefinition(It.Is<long>(l => l == expectedId), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetValue_ShouldThrowException_WhenCacheMissAfterCacheReload()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();

            var sut = new MetricDefinitionCache(catalogService.Object, logger.Object);
            await AssertUtils.ThrowsException<EntryNotFoundException>(async () => await sut.GetValue(42L, CancellationToken.None), ex =>
            {
                Assert.AreEqual("Entry with ID 42 is not in the DB", ex.Message);
            });
            catalogService.Verify(c => c.GetMetricDefinition(It.Is<long>(l => l == 42), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task InitAsync_ShouldPopulateCacheWithExistingRecords()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedInstance = "Test Instance";
            var expectedType = "Test Type";
            catalogService.Setup(c => c.GetAllMetricDefinitions(It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult<IEnumerable<MetricDefinitionEntry>>(new[] { new MetricDefinitionEntry(expectedId, expectedTopicId, expectedInstance, expectedType) }));

            var sut = new MetricDefinitionCache(catalogService.Object, logger.Object);
            var initializable = sut as IInitializable;
            await initializable.InitAsync(CancellationToken.None);
            catalogService.Verify(c => c.GetAllMetricDefinitions(It.IsAny<CancellationToken>()), Times.Exactly(2)); // This happens twice as both caches loads all records

            (var actualTopicId, var actualInstance, var actualType) = await sut.GetValue(expectedId, CancellationToken.None);

            Assert.AreEqual(expectedTopicId, actualTopicId);
            Assert.AreEqual(expectedInstance, actualInstance);
            Assert.AreEqual(expectedType, actualType);
            catalogService.Verify(c => c.GetAllMetricDefinitions(It.IsAny<CancellationToken>()), Times.Exactly(2)); // Asserting that it wasn't called a second time
        }
    }
}