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
            var expectedDimensions = new[]
            {
                ("agent", "TSLA"),
                ("action", "Buy")
            };
            var data = new MetricData(now, expectedValue, expectedNamespace, expectedName, expectedDimensions);
            var buffer = new byte[2048];

            var size = data.Serialize(buffer);

            var dataBuffer = new MetricDataBuffer();
            dataBuffer.Deserialize(buffer.AsSpan(0, size));
            var actualData = dataBuffer.Data;

            Assert.AreEqual(now, actualData.Timestamp);
            Assert.AreEqual(expectedValue, actualData.Value);
            Assert.AreEqual(expectedNamespace, actualData.Namespace);
            Assert.AreEqual(expectedName, actualData.Topic);
            AssertUtils.AreEqual(expectedDimensions.AsSpan(0, 2), actualData.Dimensions);
        }
    }
}