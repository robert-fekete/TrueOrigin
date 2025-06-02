using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector.Collectors.Tests
{
    [TestClass]
    public class FolderSizeMetricCollectorTests
    {
        [TestMethod]
        public async Task FolderSizeMetricCollectorTest()
        {
            var command = new Mock<IShellCommand>();
            var logger = new Mock<ILogger>();
            var path = "/D/JobScraper/Google";
            var description = new MetricDescription()
            {
                Namespace = "TestNamespace",
                Name = "My Folder size",
                DimensionName = "My Dimension"
            };
            var instances = new[]
            {
                new InstanceConfiguration() { Dimension = "Test 1", Value = path}
            };

            var output = "6664\t/D/JobScraper/Debug\r\n30400\t/D/JobScraper/Google\r\n72\t/D/JobScraper/Meta\r\n7301\t/D/JobScraper\r\n";
            command.Setup(c => c.Run(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<string[]>()))
                   .ReturnsAsync((output, ""));
            command.Setup(c => c.TransformPathToLinux(path)).Returns(path);

            var sut = new FolderSizeMetricCollector(description, instances, command.Object, logger.Object);
            var metrics = await sut.CollectMetrics(CancellationToken.None);

            Assert.AreEqual(1, metrics.Count());
            var actualMetric = metrics.First();
            Assert.AreEqual(30L, actualMetric.Value);
            Assert.AreEqual("TestNamespace", actualMetric.Namespace);
            Assert.AreEqual("My Folder size", actualMetric.Topic);
            Assert.AreEqual("my dimension:Test 1", actualMetric.Dimensions);
        }
    }
}