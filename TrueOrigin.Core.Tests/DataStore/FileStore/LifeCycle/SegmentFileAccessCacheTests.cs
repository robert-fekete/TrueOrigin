using Common.Core.Utils;
using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Concurrent;
using TrueOrigin.Core.DataStore.FileStore;
using TrueOrigin.Core.DataStore.FileStore.Cache;
using TrueOrigin.Core.DataStore.FileStore.LifeCycle;
using TrueOrigin.Core.MetricsClient;

namespace TrueOrigin.Core.Tests.DataStore.FileStore.LifeCycle
{
    [TestClass]
    public class SegmentFileAccessCacheTests
    {
        private readonly TimeSpan TestTimeToLive = TimeSpan.FromSeconds(15);

        [TestMethod]
        public async Task GetOrCreateAggregator_CreatesAndCachesAggregator()
        {
            var factoryMock = new Mock<ISegmentFileAccessFactory>();
            var aggregatorMock = new Mock<IMetricAggregator>();
            var metricsClientMock = new Mock<IMetricsClient>();
            var loggerMock = new Mock<ILogger>();
            var date = DateTime.UtcNow.Date;

            factoryMock.Setup(f => f.CreateAggregator(It.IsAny<SegmentFileKey>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(aggregatorMock.Object);

            var cache = new SegmentFileAccessCache(factoryMock.Object, metricsClientMock.Object, TestTimeToLive, loggerMock.Object);

            var aggregator1 = await cache.GetOrCreateAggregator("ns", "topic", BucketSize.Size1m, date, CancellationToken.None);
            var aggregator2 = await cache.GetOrCreateAggregator("ns", "topic", BucketSize.Size1m, date, CancellationToken.None);

            Assert.AreSame(aggregator1.Value, aggregator2.Value);
            factoryMock.Verify(f => f.CreateAggregator(It.IsAny<SegmentFileKey>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task GetOrCreateAggregator_ShouldntDisposeAggregatorIfSameDay()
        {
            var factoryMock = new Mock<ISegmentFileAccessFactory>();
            var aggregatorMock = new Mock<IMetricAggregator>();
            var metricsClientMock = new Mock<IMetricsClient>();
            var loggerMock = new Mock<ILogger>();
            var date = DateTime.UtcNow.Date;

            factoryMock.Setup(f => f.CreateAggregator(It.IsAny<SegmentFileKey>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(aggregatorMock.Object);

            var cache = new SegmentFileAccessCache(factoryMock.Object, metricsClientMock.Object, TestTimeToLive, loggerMock.Object);

            var aggregator1 = await cache.GetOrCreateAggregator("ns", "topic", BucketSize.Size1m, date, CancellationToken.None);
            var aggregator2 = await cache.GetOrCreateAggregator("ns", "topic", BucketSize.Size1m, date, CancellationToken.None);

            aggregatorMock.Verify(a => a.Dispose(), Times.Never);
            metricsClientMock.Verify(f => f.Emit(It.IsAny<string>(), "Cache Entry clean up", It.IsAny<string>(), 1), Times.Never);
        }

        [TestMethod]
        public async Task TryGetReader_ReturnsValue()
        {
            var factoryMock = new Mock<ISegmentFileAccessFactory>();
            var metricsClientMock = new Mock<IMetricsClient>();
            var loggerMock = new Mock<ILogger>();
            var reader = new Mock<IMetricReader>();
            var date = DateTime.UtcNow.Date;

            factoryMock.Setup(f => f.TryCreateMetricReader(It.IsAny<SegmentFileKey>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new Optional<IMetricReader>(reader.Object));

            var cache = new SegmentFileAccessCache(factoryMock.Object, metricsClientMock.Object, TestTimeToLive, loggerMock.Object);

            var result = await cache.TryGetReader("ns", "topic", BucketSize.Size1m, date, CancellationToken.None);

            Assert.AreEqual(reader.Object, result.Value);
        }

        [TestMethod]
        public async Task Dispose_DisposesResourcesAsync()
        {
            var factoryMock = new Mock<ISegmentFileAccessFactory>();
            var aggregatorMock = new Mock<IMetricAggregator>();
            var aggregatorMock2 = new Mock<IMetricAggregator>();
            var metricsClientMock = new Mock<IMetricsClient>();
            var loggerMock = new Mock<ILogger>();
            var nowDate = DateTime.UtcNow.Date;

            factoryMock.Setup(f => f.CreateAggregator(It.Is<SegmentFileKey>(k => k.SegmentFileDate == nowDate), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(aggregatorMock.Object);
            factoryMock.Setup(f => f.CreateAggregator(It.Is<SegmentFileKey>(k => k.SegmentFileDate == nowDate.AddDays(1)), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(aggregatorMock2.Object);

            var cache = new SegmentFileAccessCache(factoryMock.Object, metricsClientMock.Object, TestTimeToLive, loggerMock.Object);
            using (var aggregator = await cache.GetOrCreateAggregator("ns", "topic", BucketSize.Size1m, nowDate, CancellationToken.None)) { }
            using (var aggregator = await cache.GetOrCreateAggregator("ns", "topic", BucketSize.Size1m, nowDate.AddDays(1), CancellationToken.None)) { }

            cache.Dispose();

            aggregatorMock.Verify(a => a.Dispose(), Times.Once);
            aggregatorMock2.Verify(a => a.Dispose(), Times.Once);
            factoryMock.Verify(f => f.Dispose(), Times.Once);
            metricsClientMock.Verify(f => f.Emit("Disposed", "Segment File Access Cache", It.IsAny<string>(), 1), Times.Once);
        }
    }
}
