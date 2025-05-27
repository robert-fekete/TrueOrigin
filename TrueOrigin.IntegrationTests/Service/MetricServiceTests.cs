using Moq;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore.LifeCycle;
using TrueOrigin.Core.DataStore.ObjectPool;
using TrueOrigin.Core.DataStore.PathResolution;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.DataStore;
using TrueOrigin.Core.ObjectPool;
using TrueOrigin.Core;
using TrueOrigin.IntegrationTests.Helpers;
using Common.Primitives.Log;
using TrueOrigin.Core.InternalMetrics;
using TrueOrigin.Core.Ingestion;
using Common.Core.Utils;
using TrueOrigin.Core.Query;

namespace TrueOrigin.IntegrationTests.Service
{
    [TestClass]
    public class MetricServiceTests
    {
        [TestMethod]
        public async Task Test_Aggregation_Over_Time()
        {
            var tempName = Guid.NewGuid().ToString();
            var tempFolder = Path.Combine(Path.GetTempPath(), tempName);
            var storePath = Path.Combine(tempFolder, "store");

            var metricsService = CreateService(storePath);
            try
            {

                using (metricsService)
                {
                    var start = new DateTime(2025, 05, 27, 00, 00, 00, DateTimeKind.Utc);
                    var end = start.AddDays(7);
                    MetricData data;

                    var iter = start;
                    while (iter < end)
                    {
                        var value = (long)(iter - start).TotalMinutes;

                        data = new MetricData(iter, value, "TestNS", "Metrics Client", "instance:Queue Size;type:default");
                        await metricsService.Insert(data, CancellationToken.None);

                        iter = iter.AddMinutes(1);
                    }

                    // Emitting another metric, so the first gets out of the Last Bucket and is returned in below query
                    data = new MetricData(end.AddMinutes(10), 1, "TestNS", "Metrics Client", "instance:Queue Size;type:default");
                    await metricsService.Insert(data, CancellationToken.None);

                    // Testing 1m buckets
                    var dataPoints = await Query(metricsService, "TestNS", "Metrics Client", start, end, BucketSize.Size1m, 100, CancellationToken.None);
                    Assert.AreEqual(10080, dataPoints.Count());
                    for (int i = 0; i < 10080; i++)
                    {
                        Assert.AreEqual(i, dataPoints[i].Sum);
                        Assert.AreEqual(1, dataPoints[i].Count);
                        Assert.AreEqual(i, dataPoints[i].Min);
                        Assert.AreEqual(i, dataPoints[i].Max);
                        Assert.AreEqual(start.AddMinutes(i), dataPoints[i].Timestamp);
                    }

                    // Testing 5m buckets
                    dataPoints = await Query(metricsService, "TestNS", "Metrics Client", start, end, BucketSize.Size5m, 100, CancellationToken.None);
                    Assert.AreEqual(2016, dataPoints.Count());
                    for (int i = 0; i < 2016; i++)
                    {
                        Assert.AreEqual(10 + i * 25, dataPoints[i].Sum);
                        Assert.AreEqual(5, dataPoints[i].Count);
                        Assert.AreEqual(i * 5, dataPoints[i].Min);
                        Assert.AreEqual((i + 1) * 5 - 1, dataPoints[i].Max);
                        Assert.AreEqual(start.AddMinutes(i * 5), dataPoints[i].Timestamp);
                    }

                    // Testing 1h buckets
                    dataPoints = await Query(metricsService, "TestNS", "Metrics Client", start, end, BucketSize.Size1h, 100, CancellationToken.None);
                    Assert.AreEqual(168, dataPoints.Count());
                    for (int i = 0; i < 168; i++)
                    {
                        Assert.AreEqual(1770 + i * 3600, dataPoints[i].Sum);
                        Assert.AreEqual(60, dataPoints[i].Count);
                        Assert.AreEqual(i * 60, dataPoints[i].Min);
                        Assert.AreEqual((i + 1) * 60 - 1, dataPoints[i].Max);
                        Assert.AreEqual(start.AddMinutes(i * 60), dataPoints[i].Timestamp);
                    }

                    // Testing 12h buckets
                    dataPoints = await Query(metricsService, "TestNS", "Metrics Client", start, end, BucketSize.Size12h, 100, CancellationToken.None);
                    Assert.AreEqual(14, dataPoints.Count());
                    for (int i = 0; i < 14; i++)
                    {
                        Assert.AreEqual(258_840 + i * 518_400, dataPoints[i].Sum);
                        Assert.AreEqual(720, dataPoints[i].Count);
                        Assert.AreEqual(i * 720, dataPoints[i].Min);
                        Assert.AreEqual((i + 1) * 720 - 1, dataPoints[i].Max);
                        Assert.AreEqual(start.AddMinutes(i * 720), dataPoints[i].Timestamp);
                    }

                    // Testing 1d buckets
                    dataPoints = await Query(metricsService, "TestNS", "Metrics Client", start, end, BucketSize.Size1d, 100, CancellationToken.None);
                    Assert.AreEqual(7, dataPoints.Count());
                    for (int i = 0; i < 7; i++)
                    {
                        Assert.AreEqual(1_036_080L + i * 2_073_600L, dataPoints[i].Sum);
                        Assert.AreEqual(1440, dataPoints[i].Count);
                        Assert.AreEqual(i * 1440, dataPoints[i].Min);
                        Assert.AreEqual((i + 1) * 1440 - 1, dataPoints[i].Max);
                        Assert.AreEqual(start.AddMinutes(i * 1440), dataPoints[i].Timestamp);
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        private async Task<IList<DataPoint>> Query(IMetricsService service, string ns, string topic, DateTime from, DateTime to, BucketSize bucketSize, int pageSize, CancellationToken cancellationToken)
        {
            var dataPoints = new List<DataPoint>();
            var pagingToken = Optional.Empty<PagingToken>();
            var firstRun = true;
            while (firstRun || pagingToken.IsPresent)
            {
                var result = await service.Query(ns, topic, from, to, bucketSize, pagingToken, pageSize, cancellationToken);
                dataPoints.AddRange(result.DataPoints);
                pagingToken = result.PagingToken;
                firstRun = false;
            }

            return dataPoints;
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
            var metricDefCache = new MetricDefinitionCache(catalogService, logger.Object);
            var fileSealer = new SegmentFileSealer(accessCache, logger.Object);
            var store = new FileMetricsStore(topicCache, metricDefCache, accessCache, fileSealer, new BucketStartTimeConverter(), logger.Object);
            var service = new MetricsService(store, catalogService);

            return service;
        }
    }
}
