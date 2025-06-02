using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector.Collectors.Tests
{
    [TestClass]
    public class FreeDiskSpaceCollectorTests
    {
        [TestMethod]
        public async Task FreeDiskSpaceCollectorTest()
        {
            var command = new Mock<IShellCommand>();
            var logger = new Mock<ILogger>();
            var partition = "D:";
            var description = new MetricDescription()
            {
                Namespace = "TestNamespace",
                Name = "My Disk space",
                DimensionName = "My Dimension"
            };
            var instances = new[]
            {
                new InstanceConfiguration() { Dimension = "Test 2", Value = partition}
            };

            var output = "Filesystem            1K-blocks       Used  Available Use% Mounted on\r\nC:/Program Files/Git  487315812  443191912   44123900  91% /\r\nD:                     62680060   53432968    9247092  86% /d\r\nE:                    209715196   88348280  121366916  43% /e\r\nF:                   1680884732 1367278632  313606100  82% /f\r\nG:                    488377340  437287328   51090012  90% /g\r\nH:                     15728640     334052   15394588   3% /h\r\nS:                   2641080744  401959208 2239121536  16% /s\r\nT:                   3125171804 1162468736 1962703068  38% /t\r\nU:                   2080579236 1900502948  180076288  92% /u\r\nV:                    244196352   48515072  195681280  20% /v\r\n";
            command.Setup(c => c.Run(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<string[]>()))
                   .ReturnsAsync((output, ""));

            var sut = new FreeDiskSpaceCollector(description, instances, command.Object, logger.Object);
            var metrics = await sut.CollectMetrics(CancellationToken.None);

            Assert.AreEqual(1, metrics.Count());
            var actualMetric = metrics.First();
            Assert.AreEqual(9L, actualMetric.Value);
            Assert.AreEqual("TestNamespace", actualMetric.Namespace);
            Assert.AreEqual("My Disk space", actualMetric.Topic);
            Assert.AreEqual("my dimension:Test 2", actualMetric.Dimensions);
        }
    }
}