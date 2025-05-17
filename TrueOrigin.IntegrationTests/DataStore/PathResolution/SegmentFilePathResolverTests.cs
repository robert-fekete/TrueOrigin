using Common.Database;
using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TrueOrigin.Core;
using TrueOrigin.Core.Database;
using TrueOrigin.Core.DataStore.PathResolution;

namespace TrueOrigin.IntegrationTests.DataStore.PathResolver
{
    [TestClass]
    public class SegmentFilePathResolverTests
    {
        [TestMethod]
        public async Task GetSegment_ShouldReturnSameSegment_WhenCalledWithSameParameters()
        {
            var tempFolder = string.Empty;
            PathSegmentCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateCache();
                await Initialize(initializables);

                var segment1 = await sut.GetSegment("Test NS 1", "Test topic 1", CancellationToken.None);
                var segment2 = await sut.GetSegment("Test NS 1", "Test topic 1", CancellationToken.None);

                var invfile = Path.GetInvalidFileNameChars();
                var invpath = Path.GetInvalidPathChars();
                var a = invfile.Where(c => !invpath.Contains(c));
                var b = invpath.Where(c => !invfile.Contains(c));

                Assert.AreEqual(segment1, segment2, "Fetching segment with same parameters returned different results");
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
        public async Task GetSegment_ShouldReturnCorrectSegment()
        {
            var tempFolder = string.Empty;
            PathSegmentCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateCache();
                await Initialize(initializables);

                var segment1 = await sut.GetSegment("Test NS:1", "Test topic<1>", CancellationToken.None);

                Assert.AreEqual(@"Test_NS_1\Test_topic_1", segment1);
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
        public async Task GetSegment_ShouldReturnCorrectValues_WhenNewCacheInstanceIsUsed()
        {
            var tempFolder = string.Empty;
            PathSegmentCache? sut = null;
            try
            {
                (tempFolder, sut, var initializables) = CreateCache();
                await Initialize(initializables);
                var testNamespace = "Test NS 1";
                var testTopic = "Test topic 1";
                var segment = await sut.GetSegment(testNamespace, testTopic, CancellationToken.None);

                var sut2 = CreateCache(tempFolder);
                var initializable = sut2 as IInitializable;
                await initializable.InitAsync(CancellationToken.None);

                var segment2 = await sut2.GetSegment(testNamespace, testTopic, CancellationToken.None);
                Assert.AreEqual(segment, segment2);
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

        private static (PathSegmentCache, IEnumerable<IInitializable>) CreateCacheObject(string dbPath)
        {
            var config = new ConfigurationBuilder()
                            .AddInMemoryCollection(new Dictionary<string, string>
                            {
                                {"Test:Database:Path", dbPath},
                                {"Test:Database:AutoCreateTables", "true"},
                            })
                            .Build();

            var services = new ServiceCollection();
            services.RegisterMetricsDatabase(config.GetSection("Test"));
            var logger = new Mock<ILogger>();
            services.AddSingleton(logger.Object);

            var serviceProvider = services.BuildServiceProvider();
            var pathSegmentCompionent = serviceProvider.GetRequiredService<IDatabaseComponent<MetricsDb, PathSegmentEntry>>();
            var initializables = serviceProvider.GetRequiredService<IEnumerable<IInitializable>>();
            var service = new PathSegmentService(pathSegmentCompionent, logger.Object);
            var cache = new PathSegmentCache(service, logger.Object);

            return (cache, initializables);
        }

        private static (string, PathSegmentCache, IEnumerable<IInitializable>) CreateCache()
        {
            var dbPath = CreateDatabasePath();
            var folderPath = Path.GetDirectoryName(dbPath)!;

            (var cache, var initializables) = CreateCacheObject(dbPath);

            return (folderPath, cache, initializables);
        }

        private static PathSegmentCache CreateCache(string folderPath)
        {
            var dbPath = Path.Combine(folderPath, "catalog.db");
            (var cache, var initializables) = CreateCacheObject(dbPath);

            return cache;
        }
    }
}
