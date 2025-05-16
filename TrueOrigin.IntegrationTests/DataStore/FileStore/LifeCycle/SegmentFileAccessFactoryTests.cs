using Common.Primitives.Log;
using Moq;
using TrueOrigin.Core;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.LifeCycle;
using TrueOrigin.Core.DataStore.FileStore.ObjectPool;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.IntegrationTests.DataStore.FileStore.LifeCycle
{
    [TestClass]
    public class SegmentFileAccessFactoryTests
    {
        [TestMethod]
        public async Task TryGetReader_ShouldntCreateSegmentFile_WhenFileDoesntExistAsync()
        {
            var logger = new Mock<ILogger>();
            var factory = new Mock<ISegmentFileFactory>();
            var cache = new SegmentFileCache(factory.Object, logger.Object);
            var objectPool = new Mock<IObjectPool<MetricBucketBuffer>>();
            var sut = new SegmentFileAccessFactory(cache, objectPool.Object, logger.Object);

            var key = new SegmentFileKey("ns", "topic", BucketSize.Size1m, DateTime.UtcNow);
            await sut.TryCreateMetricReader (key, CancellationToken.None);

            factory.Verify(f => f.Create(It.IsAny<SegmentFileKey>(), It.IsAny<CancellationToken>()), Times.Never());
        }
    }
}
