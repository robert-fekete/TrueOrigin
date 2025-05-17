using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Xml.Linq;
using TrueOrigin.Core;
using TrueOrigin.Core.Cache.DatabaseBacked;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.Core.Catalog.Database.Component;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.IntegrationTests.DataStore.Cache
{
    [TestClass]
    public class CacheTests
    {
        // TODO add test where I create a new cache instance after GetId and call GetId/GetValue on the new instance
        [TestMethod]
        public async Task TopicCache_GetId_ShouldReturnSameId_WhenCalledTwiceWithSameValues()
        {
            var tempFolder = string.Empty;
            TopicCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateTopicCache();
                await Initialize(initializables);

                var id = await sut.GetId("Test NS 1", "Test topic 1", CancellationToken.None);
                var id2 = await sut.GetId("Test NS 1", "Test topic 1", CancellationToken.None);

                Assert.AreEqual(id, id2, "Fetching ID with same parameters returned different results");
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
        public async Task TopicCache_GetValue_ShouldReturnSameValues_WhenCalledAfterGetId()
        {
            var tempFolder = string.Empty;
            TopicCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateTopicCache();
                await Initialize(initializables);

                var testNamespace = "Test NS 1";
                var testTopic = "Test topic 1";
                var id = await sut.GetId(testNamespace, testTopic, CancellationToken.None);
                (var actualNamespace, var actualTopic) = await sut.GetValue(id, CancellationToken.None);

                Assert.AreEqual(testNamespace, actualNamespace);
                Assert.AreEqual(testTopic, actualTopic);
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
        public async Task TopicCache_GetValue_ShouldReturnSameValues_WhenCalledTwiceWithSameId()
        {
            var tempFolder = string.Empty;
            TopicCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateTopicCache();
                await Initialize(initializables);

                var testNamespace = "Test NS 1";
                var testTopic = "Test topic 1";
                var id = await sut.GetId(testNamespace, testTopic, CancellationToken.None);
                (var namespace1, var topic1) = await sut.GetValue(id, CancellationToken.None);
                (var namespace2, var topic2) = await sut.GetValue(id, CancellationToken.None);

                Assert.AreEqual(namespace1, namespace2);
                Assert.AreEqual(topic1, topic2);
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
        public async Task TopicCache_GetValue_ShouldThrowException_WhenIdNotFound()
        {
            var tempFolder = string.Empty;
            TopicCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateTopicCache();
                await Initialize(initializables);

                await AssertUtils.ThrowsException<EntryNotFoundException>(async () => await sut.GetValue(42L, CancellationToken.None), ex =>
                {
                    Assert.AreEqual("Entry with ID 42 is not in the DB", ex.Message);
                });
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
        public async Task TopicCache_GetValue_ShouldReturnCorrectValues_WhenNewCacheInstanceIsUsed()
        {
            var tempFolder = string.Empty;
            TopicCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateTopicCache();
                await Initialize(initializables);
                var testNamespace = "Test NS 1";
                var testTopic = "Test topic 1";
                var id = await sut.GetId(testNamespace, testTopic, CancellationToken.None);

                var sut2 = CreateTopicCache(tempFolder);
                var initializable = sut2 as IInitializable;
                await initializable.InitAsync(CancellationToken.None);

                (var namespace1, var topic1) = await sut2.GetValue(id, CancellationToken.None);
                Assert.AreEqual(testNamespace, namespace1);
                Assert.AreEqual(testTopic, topic1);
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
        public async Task MetricDefinitionCache_GetId_ShouldReturnSameId_WhenCalledTwiceWithSameValues()
        {
            var tempFolder = string.Empty;
            MetricDefinitionCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateMetricDefinitionCache();
                await Initialize(initializables);

                var id = await sut.GetId(1, "Test Instance 1", "Test type 1", CancellationToken.None);
                var id2 = await sut.GetId(1, "Test Instance 1", "Test type 1", CancellationToken.None);

                Assert.AreEqual(id, id2, "Fetching ID with same parameters returned different results");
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
        public async Task MetricDefinitionCache_GetValue_ShouldReturnSameValues_WhenCalledAfterGetId()
        {
            var tempFolder = string.Empty;
            MetricDefinitionCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateMetricDefinitionCache();
                await Initialize(initializables);

                var testTopicId = 1;
                var testInstance = "Test instance 1";
                var testType = "Test type 1";
                var id = await sut.GetId(testTopicId, testInstance, testType, CancellationToken.None);
                (var actualTopicId, var actualInstance, var actualType) = await sut.GetValue(id, CancellationToken.None);

                Assert.AreEqual(actualTopicId, testTopicId);
                Assert.AreEqual(testInstance, actualInstance);
                Assert.AreEqual(testType, actualType);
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
        public async Task MetricDefinitionCache_GetValue_ShouldReturnSameValues_WhenCalledTwiceWithSameId()
        {
            var tempFolder = string.Empty;
            MetricDefinitionCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateMetricDefinitionCache();
                await Initialize(initializables);

                var testTopicId = 1;
                var testInstance = "Test instance 1";
                var testType = "Test type 1";
                var id = await sut.GetId(testTopicId, testInstance, testType, CancellationToken.None);
                (var topicId1, var instance1, var type1) = await sut.GetValue(id, CancellationToken.None);
                (var topicId2, var instance2, var type2) = await sut.GetValue(id, CancellationToken.None);

                Assert.AreEqual(topicId1, topicId2);
                Assert.AreEqual(instance1, instance2);
                Assert.AreEqual(type1, type2);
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
        public async Task MetricDefinitionCache_GetValue_ShouldThrowException_WhenIdNotFound()
        {
            var tempFolder = string.Empty;
            MetricDefinitionCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateMetricDefinitionCache();
                await Initialize(initializables);

                await AssertUtils.ThrowsException<EntryNotFoundException>(async () => await sut.GetValue(42L, CancellationToken.None), ex =>
                {
                    Assert.AreEqual("Entry with ID 42 is not in the DB", ex.Message);
                });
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
        public async Task MetricDefinitionCache_GetValue_ShouldReturnCorrectValues_WhenNewCacheInstanceIsUsed()
        {
            var tempFolder = string.Empty;
            MetricDefinitionCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateMetricDefinitionCache();
                await Initialize(initializables);

                var testTopicId = 1;
                var testInstance = "Test instance 1";
                var testType = "Test type 1";

                var id = await sut.GetId(testTopicId, testInstance, testType, CancellationToken.None);

                var sut2 = CreateMetricDefinitionCache(tempFolder);
                var initializable = sut2 as IInitializable;
                await initializable.InitAsync(CancellationToken.None);

                (var actualTopicId, var actualInstance, var actualType) = await sut2.GetValue(id, CancellationToken.None);
                Assert.AreEqual(actualTopicId, testTopicId);
                Assert.AreEqual(testInstance, actualInstance);
                Assert.AreEqual(testType, actualType);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempFolder) && Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, true);
                }
            }
        }

        private static async Task Initialize(IEnumerable<IInitializable> initializables)
        {
            foreach (var initializable in initializables)
            {
                await initializable.InitAsync(CancellationToken.None);
            }
        }

        private static string CreateDatabasePath()
        {
            var folderName = Guid.NewGuid().ToString();
            var folderPath = Path.Combine(Path.GetTempPath(), folderName);
            var dbPath = Path.Combine(folderPath, "catalog.db");

            return dbPath;
        }

        private static (CatalogService, ILogger, IEnumerable<IInitializable>) CreateCatalogService(string dbPath)
        {
            var config = new ConfigurationBuilder()
                            .AddInMemoryCollection(new Dictionary<string, string>
                            {
                                {"Test:Database:Path", dbPath},
                                {"Test:Database:AutoCreateTables", "true"},
                            })
                            .Build();

            var services = new ServiceCollection();
            services.RegisterCatalogDatabase(config.GetSection("Test"));
            var logger = new Mock<ILogger>();
            services.AddSingleton(logger.Object);

            var serviceProvider = services.BuildServiceProvider();
            var topicDbComponent = serviceProvider.GetRequiredService<TopicDatabaseComponent>();
            var metricDefDbComponent = serviceProvider.GetRequiredService<MetricDefinitionDatabaseComponent>();
            var initializables = serviceProvider.GetRequiredService<IEnumerable<IInitializable>>();

            return (new CatalogService(topicDbComponent, metricDefDbComponent), logger.Object, initializables);
        }

        private static (string, TopicCache, IEnumerable<IInitializable>) CreateTopicCache()
        {
            var dbPath = CreateDatabasePath();
            var folderPath = Path.GetDirectoryName(dbPath)!;
            (var catalogService, var logger, var initializables) = CreateCatalogService(dbPath);
            var topicCache = new TopicCache(catalogService, logger);

            return (folderPath, topicCache, initializables);
        }

        private static TopicCache CreateTopicCache(string folderPath)
        {
            var dbPath = Path.Combine(folderPath, "catalog.db");
            (var catalogService, var logger, var initializables) = CreateCatalogService(dbPath);
            var topicCache = new TopicCache(catalogService, logger);

            return topicCache;
        }

        private static (string, MetricDefinitionCache, IEnumerable<IInitializable>) CreateMetricDefinitionCache()
        {
            var dbPath = CreateDatabasePath();
            var folderPath = Path.GetDirectoryName(dbPath)!;
            (var catalogService, var logger, var initializables) = CreateCatalogService(dbPath);
            var metricDefinitionCache = new MetricDefinitionCache(catalogService, logger);

            return (folderPath, metricDefinitionCache, initializables);
        }

        private static MetricDefinitionCache CreateMetricDefinitionCache(string folderPath)
        {
            var dbPath = Path.Combine(folderPath, "catalog.db");
            (var catalogService, var logger, var initializables) = CreateCatalogService(dbPath);
            var metricDefinitionCache = new MetricDefinitionCache(catalogService, logger);

            return metricDefinitionCache;
        }
    }
}
