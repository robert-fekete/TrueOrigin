using Common.Core.Utils;
using Common.Primitives.Log;
using Moq;
using TrueOrigin.Core;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore;
using TrueOrigin.Core.DataStore.LifeCycle;
using TrueOrigin.Core.DataStore.ObjectPool;
using TrueOrigin.Core.DataStore.PathResolution;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.Exceptions;
using TrueOrigin.Core.MetricsClient;
using TrueOrigin.Core.ObjectPool;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.IntegrationTests.DataStore
{
    [TestClass]
    public class FileMetricStoreTests
    {
        [TestMethod]
        public async Task Query_ShouldReturnNothing_IfNoDataExists()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;

                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddMinutes(1), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(0, dataPoints.Count());
                    metricsClient.Dump();
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldReturnNothing_IfAllMetricsAreInLastBucket()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddMinutes(1), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(0, dataPoints.Count());
                    Assert.AreEqual(0, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    metricsClient.Dump();
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldReturnAllDataPoints_FromBeforeLastBucket()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();
                using (sut)
                {

                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddMinutes(1), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(1, dataPoints.Count());
                    Assert.AreEqual(1, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    var dataPoint = dataPoints.First();
                    Assert.AreEqual("Queue Size", dataPoint.Instance);
                    Assert.AreEqual("default", dataPoint.Type);
                    Assert.AreEqual(1, dataPoint.Sum);
                    Assert.AreEqual(1, dataPoint.Count);
                    metricsClient.Dump();
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldReturnAllDataPoints_WhenDataIsOverMultiplePages()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();
                using (sut)
                {

                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddDays(1).AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddDays(1).AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddDays(2).AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddDays(2).AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddDays(2).AddMinutes(20), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var dataPoints = new List<DataPoint>();
                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddDays(3), BucketSize.Size1m, Optional.Empty<PagingToken>(), 2, CancellationToken.None);
                    dataPoints.AddRange(result.DataPoints);
                    Assert.IsNotNull(result.PagingToken, "Paging token is null after first query");
                    result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddDays(3), BucketSize.Size1m, Optional.Of(result.PagingToken!), 2, CancellationToken.None);
                    dataPoints.AddRange(result.DataPoints);
                    Assert.IsNotNull(result.PagingToken, "Paging token is null after second query");
                    result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddDays(3), BucketSize.Size1m, Optional.Of(result.PagingToken!), 2, CancellationToken.None);
                    dataPoints.AddRange(result.DataPoints);
                    Assert.IsNotNull(result.PagingToken, "Paging token is NOT null after third query");

                    Assert.AreEqual(6, dataPoints.Count());
                    Assert.AreEqual(6, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    var dataPoint = dataPoints.First();
                    Assert.AreEqual("Queue Size", dataPoint.Instance);
                    Assert.AreEqual("default", dataPoint.Type);
                    Assert.AreEqual(1, dataPoint.Sum);
                    Assert.AreEqual(1, dataPoint.Count);
                    metricsClient.Dump();
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Aggregate_ShouldLoadLastBuckets_WhenExist()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                var now = DateTime.UtcNow;
                using (sut)
                {
                    var data = new MetricDataBuffer();

                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                }

                (sut, var metricsClient2, var objectPool2) = CreateFileMetricStore(tempFolder);

                using (sut)
                {
                    var data = new MetricDataBuffer();

                    // Should load the last aggregator and reuse it
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddMinutes(1), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(1, dataPoints.Count());
                    Assert.AreEqual(1, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    var dataPoint = dataPoints.First();
                    Assert.AreEqual("Queue Size", dataPoint.Instance);
                    Assert.AreEqual("default", dataPoint.Type);
                    Assert.AreEqual(2, dataPoint.Sum);
                    Assert.AreEqual(2, dataPoint.Count);

                    metricsClient.Dump();
                    metricsClient2.Dump();
                }

                Assert.AreEqual(0, objectPool.InUse);
                Assert.AreEqual(0, objectPool2.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Aggregate_ShouldUseCorrectAggreagator_WhenThereAreMultiple()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(0), 2);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Different", "Aggregator", now.AddMinutes(0), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(0), 4);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), now.AddMinutes(1), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(2, dataPoints.Count());
                    Assert.AreEqual(1, dataPoints.Select(d => d.Timestamp).Distinct().Count()); // Same timestamp, different instance
                    Assert.AreEqual(2, dataPoints.Select(d => d.Instance).Distinct().Count()); // Same timestamp, different instance
                    var dataPoint = dataPoints.First();
                    Assert.AreEqual("Queue Size", dataPoint.Instance);
                    Assert.AreEqual("default", dataPoint.Type);
                    Assert.AreEqual(6, dataPoint.Sum);
                    Assert.AreEqual(2, dataPoint.Count);
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldReturnAllDataPoints_FromBeforeLastBucket_LargerThan4096()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = new DateTime(2025, 05, 09, 10, 00, 00, DateTimeKind.Utc);
                    var data = new MetricDataBuffer();

                    // We need some math magic as the last entry of the file always stays in the Last Bucket and can't be read at the moment
                    var expectedAmount = 90;
                    for (int i = 0; i < expectedAmount; i++)
                    {
                        // Last metric is always in the Last Bucket, so it's not queryable
                        data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(i * 10), 1);
                        await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    }

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(expectedAmount * 10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var to = now.AddMinutes(expectedAmount * 10);
                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), to, BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(expectedAmount, dataPoints.Count());
                    Assert.AreEqual(expectedAmount, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Aggregate_ShouldSealFile_WhenDataPointIsEmittedForNewDay()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = new DateTime(2025, 05, 09, 22, 00, 00, DateTimeKind.Utc);
                    var data = new MetricDataBuffer();

                    // We need to make sure entries from next day are entered
                    var oneHourAfterMidnight = new DateTime(2025, 05, 10, 01, 00, 00);
                    for (var i = now; i < oneHourAfterMidnight; i = i.AddMinutes(10))
                    {
                        // Last metric is always in the Last Bucket, so it's not queryable
                        data.Reset("TestNS", "Metrics Client", "Queue Size", "default", i, 1);
                        await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    }

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", oneHourAfterMidnight, 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var expectedAmount = 18;
                    var to = oneHourAfterMidnight;
                    var result = await sut.Query("TestNS", "Metrics Client", now.AddMinutes(-1), to, BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(expectedAmount, dataPoints.Count());
                    Assert.AreEqual(expectedAmount, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldReturnResultsBetweenFromAndTo()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    var totalAmount = 50;
                    for (int i = 0; i < totalAmount; i++)
                    {
                        // Last metric is always in the Last Bucket, so it's not queryable
                        data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(i * 10), 1);
                        await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    }

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes((totalAmount + 10) * 10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var minuteBucket = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 00);
                    var from = minuteBucket.AddMinutes(2 * 10);
                    var to = minuteBucket.AddMinutes((totalAmount - 3) * 10);
                    var expectedAmount = totalAmount - 2 - 2;
                    var result = await sut.Query("TestNS", "Metrics Client", from, to, BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(expectedAmount, dataPoints.Count());
                    Assert.AreEqual(expectedAmount, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    Assert.AreEqual(from, dataPoints.First().Timestamp);
                    Assert.AreEqual(to, dataPoints.Last().Timestamp);
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldReturnResultsBetweenFromAndTo_WhenBucketIsNotOneMinute()  // TODO! How do we return results that are partially in the time range
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = new DateTime(2025, 05, 10, 10, 00, 00, DateTimeKind.Utc);
                    var data = new MetricDataBuffer();

                    var totalAmount = 5;
                    for (int i = 0; i < totalAmount; i++)
                    {
                        // Last metric is always in the Last Bucket, so it's not queryable
                        data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddDays(i), 1);
                        await sut.Aggregate(data, BucketSize.Size1d, CancellationToken.None);
                    }

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddDays(totalAmount), 1);
                    await sut.Aggregate(data, BucketSize.Size1d, CancellationToken.None);

                    var from = now.AddMinutes(-1);
                    var to = now.AddDays(totalAmount - 1).AddMinutes(1);
                    var expectedAmount = totalAmount;
                    var result = await sut.Query("TestNS", "Metrics Client", from, to, BucketSize.Size1d, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(expectedAmount, dataPoints.Count());
                    Assert.AreEqual(expectedAmount, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    Assert.AreEqual(from.Date, dataPoints.First().Timestamp);
                    Assert.AreEqual(to.Date, dataPoints.Last().Timestamp);
                }

                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldReturnResultsBetweenFromAndTo_WhenThereAreDaysWithoutData()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    var totalAmount = 50;
                    for (int i = 0; i < totalAmount; i++)
                    {
                        // Last metric is always in the Last Bucket, so it's not queryable
                        data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(i * 10), 1);
                        await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    }

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes((totalAmount + 10) * 10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var minuteBucket = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 00);
                    var from = minuteBucket.AddDays(-5);
                    var to = minuteBucket.AddDays(5);
                    var expectedAmount = totalAmount;
                    var result = await sut.Query("TestNS", "Metrics Client", from, to, BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(expectedAmount, dataPoints.Count());
                    Assert.AreEqual(expectedAmount, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    Assert.AreEqual(minuteBucket, dataPoints.First().Timestamp);
                }
                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Aggregate_ShouldCorrectlyAggregateDataPoints()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 2);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 3);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 4);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 5);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var minuteBucket = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 00);
                    var result = await sut.Query("TestNS", "Metrics Client", minuteBucket, minuteBucket, BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(1, dataPoints.Count());
                    Assert.AreEqual(1, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    Assert.AreEqual(minuteBucket, dataPoints.First().Timestamp);
                    Assert.AreEqual(1, dataPoints.First().Min);
                    Assert.AreEqual(5, dataPoints.First().Max);
                    Assert.AreEqual(15, dataPoints.First().Sum);
                    Assert.AreEqual(5, dataPoints.First().Count);
                    Assert.AreEqual(3.0M, dataPoints.First().Average, 0.01M);
                }
                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Test_MixingUpWritesAndReads()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();

                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var minuteBucket = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 00);
                    var result = await sut.Query("TestNS", "Metrics Client", minuteBucket, minuteBucket, BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints = result.DataPoints;

                    Assert.AreEqual(1, dataPoints.Count());
                    Assert.AreEqual(1, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                    Assert.AreEqual(minuteBucket, dataPoints.First().Timestamp);
                    Assert.AreEqual(1, dataPoints.First().Min);
                    Assert.AreEqual(1, dataPoints.First().Max);
                    Assert.AreEqual(1, dataPoints.First().Sum);
                    Assert.AreEqual(1, dataPoints.First().Count);
                    Assert.AreEqual(1.0M, dataPoints.First().Average, 0.01M);


                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 5);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(20), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var result2 = await sut.Query("TestNS", "Metrics Client", minuteBucket, minuteBucket.AddMinutes(10), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                    var dataPoints2 = result2.DataPoints;

                    Assert.AreEqual(2, dataPoints2.Count());
                    Assert.AreEqual(2, dataPoints2.Select(d => d.Timestamp).Distinct().Count());
                    Assert.AreEqual(minuteBucket.AddMinutes(10), dataPoints2.Last().Timestamp);
                    Assert.AreEqual(1, dataPoints2.Last().Min);
                    Assert.AreEqual(5, dataPoints2.Last().Max);
                    Assert.AreEqual(6, dataPoints2.Last().Sum);
                    Assert.AreEqual(2, dataPoints2.Last().Count);
                    Assert.AreEqual(3.0M, dataPoints2.Last().Average, 0.01M);
                }

                Assert.AreEqual(0, objectPool.InUse);
                metricsClient.Dump();
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Test_Concurrent_Access()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, sut, var metricsClient, var objectPool) = CreateFileMetricStore();

                using (sut)
                {
                    var now = DateTime.UtcNow;
                    var data = new MetricDataBuffer();
                    var startReading = new ManualResetEventSlim();
                    var finishedWriting = new ManualResetEventSlim();


                    // Last metric is always in the Last Bucket, so it's not queryable
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                    data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 1);
                    await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                    var minuteBucket = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 00);

                    var firstReaderTask = Task.Run(async () =>
                    {
                        startReading.Set();

                        var result = await sut.Query("TestNS", "Metrics Client", minuteBucket, minuteBucket, BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                        var dataPoints = result.DataPoints;
                        Assert.AreEqual(1, dataPoints.Count());
                        Assert.AreEqual(minuteBucket, dataPoints.First().Timestamp);
                        Assert.AreEqual(1, dataPoints.First().Min);
                        Assert.AreEqual(1, dataPoints.First().Max);
                        Assert.AreEqual(1, dataPoints.First().Sum);
                        Assert.AreEqual(1, dataPoints.First().Count);
                        Assert.AreEqual(1.0M, dataPoints.First().Average, 0.01M);
                    });
                    var writerTask = Task.Run(async () =>
                    {
                        startReading.Set();
                        await Task.Delay(50);


                        // Last metric is always in the Last Bucket, so it's not queryable
                        data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(10), 5);
                        await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                        // Emitting a second metric, so the first gets out of the Last Bucket and is returned in below query
                        data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now.AddMinutes(20), 1);
                        await sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None);

                        finishedWriting.Set();
                    });
                    var secondReader = Task.Run(async () =>
                    {
                        finishedWriting.Wait();

                        var result = await sut.Query("TestNS", "Metrics Client", minuteBucket, minuteBucket.AddMinutes(10), BucketSize.Size1m, Optional.Empty<PagingToken>(), 100, CancellationToken.None);
                        var dataPoints = result.DataPoints;

                        Assert.AreEqual(2, dataPoints.Count());
                        Assert.AreEqual(2, dataPoints.Select(d => d.Timestamp).Distinct().Count());
                        Assert.AreEqual(minuteBucket.AddMinutes(10), dataPoints.Last().Timestamp);
                        Assert.AreEqual(1, dataPoints.Last().Min);
                        Assert.AreEqual(5, dataPoints.Last().Max);
                        Assert.AreEqual(6, dataPoints.Last().Sum);
                        Assert.AreEqual(2, dataPoints.Last().Count);
                        Assert.AreEqual(3.0M, dataPoints.Last().Average, 0.01M);
                    });

                    await Task.WhenAll(firstReaderTask, writerTask, secondReader);
                }
                Assert.AreEqual(0, objectPool.InUse);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Aggregate_ShouldThrowOperationFailedException_WhenExceptionWasThrown()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, var catalogService, sut) = CreateFileMetricStoreWithError();

                var now = DateTime.UtcNow;
                var data = new MetricDataBuffer();

                data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 1);

                await AssertUtils.ThrowsException<OperationFailedException>(() => sut.Aggregate(data, BucketSize.Size1m, CancellationToken.None), ex =>
                {
                    var expectedPrefix = "Failed to aggregate metric data";
                    Assert.AreEqual(expectedPrefix, ex.Message.Substring(0, expectedPrefix.Length));
                    Assert.IsNotNull(ex.InnerException);
                    var expectedInnerPrefix = "Cannot access a disposed object";
                    Assert.AreEqual(expectedInnerPrefix, ex.InnerException.Message.Substring(0, expectedInnerPrefix.Length));
                });
            }
            finally
            {
                sut?.Dispose();
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        [TestMethod]
        public async Task Query_ShouldThrowOperationFailedException_WhenExceptionWasThrown()
        {
            var tempFolder = string.Empty;
            FileMetricsStore? sut = null;
            try
            {
                (tempFolder, var catalogService, sut) = CreateFileMetricStoreWithError();

                var now = DateTime.UtcNow;
                var data = new MetricDataBuffer();

                var bucketSize = BucketSize.Size1m;
                var ct = CancellationToken.None;
                await AssertUtils.ThrowsException<OperationFailedException>(() => sut.Query("TestNS", "Metrics Client", now, now, bucketSize, Optional.Empty<PagingToken>(), 100, ct), ex =>
                {
                    var expectedPrefix = "Failed to query metric data";
                    Assert.AreEqual(expectedPrefix, ex.Message.Substring(0, expectedPrefix.Length));
                    Assert.IsNotNull(ex.InnerException);
                    var expectedInnerPrefix = "Cannot access a disposed object";
                    Assert.AreEqual(expectedInnerPrefix, ex.InnerException.Message.Substring(0, expectedInnerPrefix.Length));
                });
            }
            finally
            {
                sut?.Dispose();
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        private static (string, FileMetricsStore, AggregatingMetricsClient, ObjectPoolWrapper<MetricBucketBuffer>) CreateFileMetricStore()
        {
            var storeName = Guid.NewGuid().ToString();
            var storeFolderPath = Path.Combine(Path.GetTempPath(), storeName);
            (var metricStore, var metricsClient, var objectPool) = CreateFileMetricStore(storeFolderPath);

            return (storeFolderPath, metricStore, metricsClient, objectPool);
        }

        private static (FileMetricsStore, AggregatingMetricsClient, ObjectPoolWrapper<MetricBucketBuffer>) CreateFileMetricStore(string storeFolderPath)
        {
            var config = new MetricsStoreConfiguration
            {
                FileStorePath = storeFolderPath
            };
            var logger = new Mock<ILogger>();
            var objectPool = new ObjectPoolWrapper<MetricBucketBuffer>(new MetricBufferPooledPolicy());
            var pathSegmentService = new InMemoryPathSegmentService();
            var pathSegmentCache = new PathSegmentCache(pathSegmentService, logger.Object);
            var pathResolver = new SegmentFilePathResolver(config, pathSegmentCache);
            var fileFactory = new SegmentFileFactory(pathResolver, objectPool, logger.Object);
            var fileCache = new SegmentFileCache(fileFactory, logger.Object);
            var accessFactory = new SegmentFileAccessFactory(fileCache, objectPool, logger.Object);
            var metricsClient = new AggregatingMetricsClient();
            var accessCache = new SegmentFileAccessCache(accessFactory, metricsClient, logger.Object);
            var catalogService = new InMemoryCatalogService();
            var topicCache = new TopicCache(catalogService, logger.Object);
            var metricDefCache = new MetricDefinitionCache(catalogService, logger.Object);
            var fileSealer = new SegmentFileSealer(accessCache, logger.Object);
            var store = new FileMetricsStore(topicCache, metricDefCache, accessCache, fileSealer, new BucketStartTimeConverter(), logger.Object);

            return (store, metricsClient, objectPool);
        }

        private static (string, Mock<ISegmentFileAccessCache>, FileMetricsStore) CreateFileMetricStoreWithError()
        {
            var storeName = Guid.NewGuid().ToString();
            var storeFolderPath = Path.Combine(Path.GetTempPath(), storeName);
            var config = new MetricsStoreConfiguration
            {
                FileStorePath = storeFolderPath
            };
            var logger = new Mock<ILogger>();
            var accessCache = new Mock<ISegmentFileAccessCache>();
            var catalogService = new InMemoryCatalogService();
            accessCache.Setup(c => c.GetOrCreateAggregator(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BucketSize>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Throws(() => new ObjectDisposedException("Error oh-oh"));
            accessCache.Setup(c => c.TryGetReader(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BucketSize>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Throws(() => new ObjectDisposedException("Error oh-oh"));
            var topicCache = new TopicCache(catalogService, logger.Object);
            var metricDefCache = new MetricDefinitionCache(catalogService, logger.Object);
            var fileSealer = new SegmentFileSealer(accessCache.Object, logger.Object);
            var store = new FileMetricsStore(topicCache, metricDefCache, accessCache.Object, fileSealer, new BucketStartTimeConverter(), logger.Object);

            return (storeFolderPath, accessCache, store);
        }
    }
}