using Microsoft.VisualStudio.TestTools.UnitTesting;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.Core.Ingestion.Tests
{
    [TestClass]
    public class MetricDataBufferTests
    {
        [TestMethod ]
        public void TestSerializationRoundTrip()
        {
            var now = DateTime.Now;
            var expectedValue = 123;
            var expectedNamespace = "TestNS";
            var expectedName = "Trading";
            var dimensions = new[]
            {
                ("agent", "TSLA"),
                ("action", "Buy")
            };
            var expectedDimensions = string.Join(";", dimensions.Select(p => $"{p.Item1}:{p.Item2}"));
            var dataBuffer = new MetricDataBuilder();
            dataBuffer.Reset(now, expectedValue, expectedNamespace, expectedName, dimensions[0], dimensions[1]);
            var buffer = new byte[2048];

            var size = dataBuffer.Serialize(buffer);

            var actualData = new MetricData();
            var deserializer = new MetricDataDeserializer();
            deserializer.Deserialize(buffer.AsSpan(0, size), actualData);

            Assert.AreEqual(now, actualData.Timestamp);
            Assert.AreEqual(expectedValue, actualData.Value);
            Assert.AreEqual(expectedNamespace, actualData.Namespace);
            Assert.AreEqual(expectedName, actualData.Topic);
            Assert.AreEqual(expectedDimensions, actualData.Dimensions);
        }
    }
}