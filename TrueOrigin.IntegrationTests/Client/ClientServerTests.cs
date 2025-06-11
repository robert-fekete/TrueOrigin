using Common.Core.Utils;
using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Moq;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Client.Publishing;
using TrueOrigin.Core;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore;
using TrueOrigin.Core.DataStore.LifeCycle;
using TrueOrigin.Core.DataStore.ObjectPool;
using TrueOrigin.Core.DataStore.PathResolution;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.Core.InternalMetrics;
using TrueOrigin.Core.ObjectPool;
using TrueOrigin.Core.Query;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.IntegrationTests.Client
{
    [TestClass]
    public class ClientServerTests
    {
        [TestMethod]
        public async Task Emit_Single_DataPoint()
        {
            var now = DateTime.UtcNow;
            var expectedBucketStart = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 00);

            await RunTest(client =>
            {
                // Arrange
                client.Emit(10, "Queue Size", ("owner", "Client"), ("action", "test"));
            },
            async metricsService =>
            {
                // Act
                var data = await metricsService.Query("Test Namespace", "Queue Size", now.AddMinutes(-5), now.AddMinutes(5), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);

                // Assert
                Assert.AreEqual("Test Namespace", data.DataPoints.First().Namespace);
                Assert.AreEqual("Queue Size", data.DataPoints.First().Topic);
                Assert.AreEqual("owner:Client;action:test", data.DataPoints.First().Dimensions);
                Assert.IsTrue(expectedBucketStart - data.DataPoints.First().Timestamp <= TimeSpan.FromMinutes(1), $"Incorrect timestamp. Expected: {expectedBucketStart}, Actual: {data.DataPoints.First().Timestamp}");
                Assert.AreEqual(10, data.DataPoints.First().Sum);
            }, now.AddHours(1));
        }

        [TestMethod]
        public async Task Emit_WithVariable_Dimension_Lengths()
        {
            var now = DateTime.UtcNow;

            await RunTest(client =>
            {
                // Arrange
                client.Emit(10, "Queue Size");
                client.Emit(20, "Queue Size", ("owner", "Client2"));
                client.Emit(40, "Queue Size", ("owner", "Client3"), ("action", "test3"));
                client.Emit(80, "Queue Size", ("owner", "Client4"), ("action", "test4"), ("type", "type4"));
            },
            async metricsService =>
            {
                // Act
                var data = await metricsService.Query("Test Namespace", "Queue Size", now.AddMinutes(-50), now.AddMinutes(5), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                var points = data.DataPoints.ToArray();
                // Assert
                Assert.AreEqual(4, points.Length);

                Assert.AreEqual("Test Namespace", points[0].Namespace);
                Assert.AreEqual("Queue Size", points[0].Topic);
                Assert.AreEqual("(default)", points[0].Dimensions);
                Assert.AreEqual(10, points[0].Sum);

                Assert.AreEqual("Test Namespace", points[1].Namespace);
                Assert.AreEqual("Queue Size", points[1].Topic);
                Assert.AreEqual("owner:Client2", points[1].Dimensions);
                Assert.AreEqual(20, points[1].Sum);

                Assert.AreEqual("Test Namespace", points[2].Namespace);
                Assert.AreEqual("Queue Size", points[2].Topic);
                Assert.AreEqual("owner:Client3;action:test3", points[2].Dimensions);
                Assert.AreEqual(40, points[2].Sum);

                Assert.AreEqual("Test Namespace", points[3].Namespace);
                Assert.AreEqual("Queue Size", points[3].Topic);
                Assert.AreEqual("owner:Client4;action:test4;type:type4", points[3].Dimensions);
                Assert.AreEqual(80, points[3].Sum);
            }, now.AddHours(1));
        }

        [TestMethod]
        public async Task Emit_WithNamespace_WithVariable_Dimension_Lengths()
        {
            var now = DateTime.UtcNow;

            await RunTest(client =>
            {
                // Arrange
                client.Emit(10, "Test Namespace", "Queue Size");
                client.Emit(20, "Test Namespace", "Queue Size", ("owner", "Client2"));
                client.Emit(40, "Test Namespace", "Queue Size", ("owner", "Client3"), ("action", "test3"));
                client.Emit(80, "Test Namespace", "Queue Size", ("owner", "Client4"), ("action", "test4"), ("type", "type4"));
            },
            async metricsService =>
            {
                // Act
                var data = await metricsService.Query("Test Namespace", "Queue Size", now.AddMinutes(-50), now.AddMinutes(5), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                var points = data.DataPoints.ToArray();
                // Assert
                Assert.AreEqual(4, points.Length);

                Assert.AreEqual("Test Namespace", points[0].Namespace);
                Assert.AreEqual("Queue Size", points[0].Topic);
                Assert.AreEqual("(default)", points[0].Dimensions);
                Assert.AreEqual(10, points[0].Sum);

                Assert.AreEqual("Test Namespace", points[1].Namespace);
                Assert.AreEqual("Queue Size", points[1].Topic);
                Assert.AreEqual("owner:Client2", points[1].Dimensions);
                Assert.AreEqual(20, points[1].Sum);

                Assert.AreEqual("Test Namespace", points[2].Namespace);
                Assert.AreEqual("Queue Size", points[2].Topic);
                Assert.AreEqual("owner:Client3;action:test3", points[2].Dimensions);
                Assert.AreEqual(40, points[2].Sum);

                Assert.AreEqual("Test Namespace", points[3].Namespace);
                Assert.AreEqual("Queue Size", points[3].Topic);
                Assert.AreEqual("owner:Client4;action:test4;type:type4", points[3].Dimensions);
                Assert.AreEqual(80, points[3].Sum);
            }, now.AddHours(1));
        }

        [TestMethod]
        public async Task Test_IfSubsequentProcessFolder_UsesPositionInIngestionFile()
        {
            var now = DateTime.UtcNow;
            var tempName = Guid.NewGuid().ToString();
            var tempFolder = Path.Combine(Path.GetTempPath(), tempName);

            var storePath = Path.Combine(tempFolder, "store");
            var busPath = Path.Combine(tempFolder, "bus");
            var backgroundService = CreateClient(busPath);
            var client = backgroundService.CreateClient();

            var metricsService = CreateService(storePath);

            var fileProcessor = CreateProcessor(metricsService, busPath, true);

            try
            {
                await (backgroundService as IInitializable).InitAsync(CancellationToken.None);

                // Arrange
                client.Emit(10, "Queue Size");
                client.Emit(20, "Queue Size", ("owner", "Client2"));
                client.Emit(40, "Queue Size", ("owner", "Client3"), ("action", "test3"));
                client.Emit(80, "Queue Size", ("owner", "Client4"), ("action", "test4"), ("type", "type4"));

                await Task.Delay(500);
                backgroundService.Dispose();

                // Process folders stops after first metrics, so for 4 metrics we need to call it 4 times
                await fileProcessor.ProcessFolders(CancellationToken.None);
                await fileProcessor.ProcessFolders(CancellationToken.None);
                await fileProcessor.ProcessFolders(CancellationToken.None);
                await fileProcessor.ProcessFolders(CancellationToken.None);

                // Need a data point to reset the last bucket and allow the query to return the test data points
                var resetData = new MetricData(now.AddHours(1), 0, "Test Namespace", "Queue Size", "");
                await metricsService.Insert(resetData, CancellationToken.None);

                // Act
                var data = await metricsService.Query("Test Namespace", "Queue Size", now.AddMinutes(-50), now.AddMinutes(5), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                var points = data.DataPoints.ToArray();

                // Assert
                Assert.AreEqual(4, points.Length);

                Assert.AreEqual("Test Namespace", points[0].Namespace);
                Assert.AreEqual("Queue Size", points[0].Topic);
                Assert.AreEqual("(default)", points[0].Dimensions);
                Assert.AreEqual(10, points[0].Sum);

                Assert.AreEqual("Test Namespace", points[1].Namespace);
                Assert.AreEqual("Queue Size", points[1].Topic);
                Assert.AreEqual("owner:Client2", points[1].Dimensions);
                Assert.AreEqual(20, points[1].Sum);

                Assert.AreEqual("Test Namespace", points[2].Namespace);
                Assert.AreEqual("Queue Size", points[2].Topic);
                Assert.AreEqual("owner:Client3;action:test3", points[2].Dimensions);
                Assert.AreEqual(40, points[2].Sum);

                Assert.AreEqual("Test Namespace", points[3].Namespace);
                Assert.AreEqual("Queue Size", points[3].Topic);
                Assert.AreEqual("owner:Client4;action:test4;type:type4", points[3].Dimensions);
                Assert.AreEqual(80, points[3].Sum);
            }
            finally
            {
                backgroundService.Dispose();
                metricsService.Dispose();
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        public async Task RunTest(Action<TrueOrigin.Client.IMetricsClient> arrange, Func<IMetricsService, Task> assert, DateTime resetTime)
        {
            var tempName = Guid.NewGuid().ToString();
            var tempFolder = Path.Combine(Path.GetTempPath(), tempName);

            var storePath = Path.Combine(tempFolder, "store");
            var busPath = Path.Combine(tempFolder, "bus");
            var backgroundService = CreateClient(busPath);
            var client = backgroundService.CreateClient();

            var metricsService = CreateService(storePath);

            var fileProcessor = CreateProcessor(metricsService, busPath, false);

            try
            {
                await (backgroundService as IInitializable).InitAsync(CancellationToken.None);

                arrange(client);

                await Task.Delay(500);
                backgroundService.Dispose();

                await fileProcessor.ProcessFolders(CancellationToken.None);

                // Need a data point to reset the last bucket and allow the query to return the test data points
                var resetData = new MetricData(resetTime, 0, "Test Namespace", "Queue Size", "");
                await metricsService.Insert(resetData, CancellationToken.None);

                await assert(metricsService);
            }
            finally
            {
                backgroundService.Dispose();
                metricsService.Dispose();
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        private static MetricsBackgroundService CreateClient(string busPath)
        {
            var logger = new Mock<ILogger>();
            var clientConfig = new MetricsConfig()
            {
                PublishFolderPath = busPath,
                PublishFilePrefix = "test",
                DefaultNamespace = "Test Namespace",
                IsDebugFileRotation = true,
                LoopSleepTime = TimeSpan.FromMinutes(10),
                QueueSizeReportingInterval = TimeSpan.FromMinutes(10),
            };
            var filePublisher = new FilePublisher(clientConfig, logger.Object);
            var objectPool = new MetricsBuilderObjectPool(logger.Object);
            var backgroundService = new MetricsBackgroundService(clientConfig, filePublisher, objectPool, logger.Object);
            return backgroundService;
        }

        private static IMetricsService CreateService(string storePath)
        {
            var config = new MetricsStoreConfiguration
            {
                FileStorePath = storePath
            };
            var logger = new Mock<ILogger>();
            var objectPool = new ObjectPoolWrapper<MetricBucketBuffer>(new MetricBufferPooledPolicy());
            var pathSegmentService = new InMemoryPathSegmentService();
            var pathSegmentCache = new PathSegmentCache(pathSegmentService, logger.Object);
            var pathResolver = new SegmentFilePathResolver(config, pathSegmentCache);
            var fileFactory = new SegmentFileFactory(pathResolver, objectPool, logger.Object);
            var fileCache = new SegmentFileCache(fileFactory, logger.Object);
            var accessFactory = new SegmentFileAccessFactory(fileCache, objectPool, logger.Object);
            var metricsClient = new Mock<IMetricsClient>();
            var accessCache = new SegmentFileAccessCache(accessFactory, metricsClient.Object, logger.Object);
            var catalogService = new InMemoryCatalogService();
            var topicCache = new TopicCache(catalogService, logger.Object);
            var metricDefCache = new DimensionsCache(catalogService, logger.Object);
            var fileSealer = new SegmentFileSealer(accessCache, logger.Object);
            var store = new FileMetricsStore(topicCache, metricDefCache, accessCache, fileSealer, new BucketStartTimeConverter(), logger.Object);
            var service = new MetricsService(store, catalogService);

            return service;
        }

        private static FileProcessor CreateProcessor(IMetricsService service, string busPath, bool withError)
        {
            var logger = new Mock<ILogger>();
            var metricsClient = new Mock<IMetricsClient>();
            if (withError)
            {
                logger.Setup(l => l.LogTraceAsync(It.Is<string>(s => s.StartsWith("Emitted data point")), It.IsAny<CancellationToken>())).Throws<IOException>();
            }
            var config = new ServerConfig()
            {
                PublishFolderPaths = new[] { busPath },
                ProcessingLoopSleepTime = TimeSpan.FromMilliseconds(100),
            };
            var deserializer = new MetricDataDeserializer();
            var processor = new FileProcessor(config, service, deserializer, metricsClient.Object, logger.Object);

            return processor;
        }
    }
}
