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
    public class DimensionsCacheTests
    {
        [TestMethod]
        public async Task GetId_ShouldCreateEntry_WhenEntryDoesntExistInCacheAsync()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedDimensions = "Test Dimensions";
            catalogService.Setup(c => c.CreateDimensions(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<long, string, CancellationToken>((topicId, dimensions, ct) => Task.FromResult(new DimensionsEntry(expectedId, topicId, dimensions, false)));

            var sut = new DimensionsCache(catalogService.Object, logger.Object);
            var id = await sut.GetId(expectedTopicId, expectedDimensions, CancellationToken.None);

            Assert.AreEqual(expectedId, id);
            catalogService.Verify(c => c.CreateDimensions(It.Is<long>(l => l == expectedTopicId), It.Is<string>(s => s == expectedDimensions), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetId_ShouldPopulateCache_WhenEntryDidntExist()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedDimensions = "Test Dimensions";
            catalogService.Setup(c => c.CreateDimensions(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<long, string, CancellationToken>((topicId, dimensions, ct) => Task.FromResult(new DimensionsEntry(expectedId, topicId, dimensions, false)));

            var sut = new DimensionsCache(catalogService.Object, logger.Object);
            var id = await sut.GetId(expectedTopicId, expectedDimensions, CancellationToken.None);
            var id2 = await sut.GetId(expectedTopicId, expectedDimensions, CancellationToken.None);

            catalogService.Verify(c => c.GetAllDimensions(It.IsAny<CancellationToken>()), Times.Never());
            catalogService.Verify(c => c.CreateDimensions(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetValue_ShouldPrefetchValues_WhenCacheMiss()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedDimensions = "Test Dimensions";
            catalogService.Setup(c => c.GetDimensions(It.IsAny<long>(), It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult<DimensionsEntry?>(new DimensionsEntry(expectedId, expectedTopicId, expectedDimensions, false)));

            var sut = new DimensionsCache(catalogService.Object, logger.Object);
            (var actualTopicId, var actualDimensions) = await sut.GetValue(expectedId, CancellationToken.None);

            Assert.AreEqual(expectedTopicId, actualTopicId);
            Assert.AreEqual(expectedDimensions, actualDimensions);
            catalogService.Verify(c => c.GetDimensions(It.Is<long>(l => l == expectedId), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task GetValue_ShouldThrowException_WhenCacheMissAfterCacheReload()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();

            catalogService.Setup(c => c.GetDimensions(It.Is<long>(l => l == 42), It.IsAny<CancellationToken>())).Returns(async () => { await Task.Delay(1000); return null; });
            var sut = new DimensionsCache(catalogService.Object, logger.Object);
            await ExceptionAssert.ThrowsException<EntryNotFoundException>(async () => await sut.GetValue(42L, CancellationToken.None),
                                                                          "Entry with ID 42 is not in the DB");

            catalogService.Verify(c => c.GetDimensions(It.Is<long>(l => l == 42), It.IsAny<CancellationToken>()), Times.Once());
        }

        [TestMethod]
        public async Task InitAsync_ShouldPopulateCacheWithExistingRecords()
        {
            var logger = new Mock<ILogger>();
            var catalogService = new Mock<ICatalogService>();
            var expectedId = 123;
            var expectedTopicId = 456;
            var expectedDimensions = "Test Dimensions";
            catalogService.Setup(c => c.GetAllDimensions(It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult<IEnumerable<DimensionsEntry>>(new[] { new DimensionsEntry(expectedId, expectedTopicId, expectedDimensions, false) }));

            var sut = new DimensionsCache(catalogService.Object, logger.Object);
            var initializable = sut as IInitializable;
            await initializable.InitAsync(CancellationToken.None);
            catalogService.Verify(c => c.GetAllDimensions(It.IsAny<CancellationToken>()), Times.Exactly(2)); // This happens twice as both caches loads all records

            (var actualTopicId, var actualDimensions) = await sut.GetValue(expectedId, CancellationToken.None);

            Assert.AreEqual(expectedTopicId, actualTopicId);
            Assert.AreEqual(expectedDimensions, actualDimensions);
            catalogService.Verify(c => c.GetAllDimensions(It.IsAny<CancellationToken>()), Times.Exactly(2)); // Asserting that it wasn't called a second time
        }
    }
}