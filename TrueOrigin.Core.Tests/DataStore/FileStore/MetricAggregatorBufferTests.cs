using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TrueOrigin.Core.DataStore.FileStore.Tests
{
    [TestClass]
    public class MetricAggregatorBufferTests
    {
        [TestMethod]
        public void SerializeDeserialize_PreservesValues()
        {
            var buffer = new MetricAggregatorBufferV1();
            var timestamp = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            buffer.Reset(timestamp, 12345);
            buffer.Aggregate(10);
            buffer.Aggregate(20);
            buffer.Aggregate(30);

            var data = new byte[MetricAggregatorBufferV1.TOTAL_SIZE];
            buffer.Serialize(data);

            var restored = new MetricAggregatorBufferV1();
            restored.Deserialize(data);

            Assert.AreEqual(timestamp, restored.BucketStartTimestamp);
            Assert.AreEqual(12345, restored.MetricDefinitionId);
            Assert.AreEqual(10, GetPrivateField(restored, "min"));
            Assert.AreEqual(30, GetPrivateField(restored, "max"));
            Assert.AreEqual(60, GetPrivateField(restored, "sum"));
            Assert.AreEqual(3, GetPrivateField(restored, "count"));
        }

        [TestMethod]
        public void Deserialize_FromSameBuffer_ProducesIdenticalState()
        {
            var buffer = new MetricAggregatorBufferV1();
            buffer.Reset(new DateTime(2024, 5, 2, 12, 0, 0, DateTimeKind.Utc), 999);
            buffer.Aggregate(50);
            buffer.Aggregate(100);

            var data = new byte[MetricAggregatorBufferV1.TOTAL_SIZE];
            buffer.Serialize(data);

            var restored1 = new MetricAggregatorBufferV1();
            restored1.Deserialize(data);

            var restored2 = new MetricAggregatorBufferV1();
            restored2.Deserialize(data);

            Assert.AreEqual(restored1.BucketStartTimestamp, restored2.BucketStartTimestamp);
            Assert.AreEqual(restored1.MetricDefinitionId, restored2.MetricDefinitionId);
            Assert.AreEqual(GetPrivateField(restored1, "min"), GetPrivateField(restored2, "min"));
            Assert.AreEqual(GetPrivateField(restored1, "max"), GetPrivateField(restored2, "max"));
            Assert.AreEqual(GetPrivateField(restored1, "sum"), GetPrivateField(restored2, "sum"));
            Assert.AreEqual(GetPrivateField(restored1, "count"), GetPrivateField(restored2, "count"));
        }

        [TestMethod]
        public void Aggregate_Min_ComputesCorrectly()
        {
            var buffer = new MetricAggregatorBufferV1();
            buffer.Aggregate(100);
            buffer.Aggregate(50);
            buffer.Aggregate(200);

            var data = new byte[MetricAggregatorBufferV1.TOTAL_SIZE];
            buffer.Serialize(data);

            var restored = new MetricAggregatorBufferV1();
            restored.Deserialize(data);

            Assert.AreEqual(50, GetPrivateField(restored, "min"));
        }

        [TestMethod]
        public void Aggregate_Max_ComputesCorrectly()
        {
            var buffer = new MetricAggregatorBufferV1();
            buffer.Aggregate(100);
            buffer.Aggregate(150);
            buffer.Aggregate(75);

            var data = new byte[MetricAggregatorBufferV1.TOTAL_SIZE];
            buffer.Serialize(data);

            var restored = new MetricAggregatorBufferV1();
            restored.Deserialize(data);

            Assert.AreEqual(150, GetPrivateField(restored, "max"));
        }

        [TestMethod]
        public void Aggregate_Sum_ComputesCorrectly()
        {
            var buffer = new MetricAggregatorBufferV1();
            buffer.Aggregate(10);
            buffer.Aggregate(20);
            buffer.Aggregate(30);

            var data = new byte[MetricAggregatorBufferV1.TOTAL_SIZE];
            buffer.Serialize(data);

            var restored = new MetricAggregatorBufferV1();
            restored.Deserialize(data);

            Assert.AreEqual(60, GetPrivateField(restored, "sum"));
        }

        [TestMethod]
        public void Aggregate_Count_ComputesCorrectly()
        {
            var buffer = new MetricAggregatorBufferV1();
            buffer.Aggregate(5);
            buffer.Aggregate(10);
            buffer.Aggregate(15);
            buffer.Aggregate(20);

            var data = new byte[MetricAggregatorBufferV1.TOTAL_SIZE];
            buffer.Serialize(data);

            var restored = new MetricAggregatorBufferV1();
            restored.Deserialize(data);

            Assert.AreEqual(4, GetPrivateField(restored, "count"));
        }

        [TestMethod]
        public void Reset_ThenAggregate_InitializesCorrectly()
        {
            var buffer = new MetricAggregatorBufferV1();
            var now = DateTime.UtcNow;
            buffer.Reset(now, 10101);
            buffer.Aggregate(777);

            var data = new byte[MetricAggregatorBufferV1.TOTAL_SIZE];
            buffer.Serialize(data);

            var restored = new MetricAggregatorBufferV1();
            restored.Deserialize(data);

            Assert.AreEqual(777, GetPrivateField(restored, "min"));
            Assert.AreEqual(777, GetPrivateField(restored, "max"));
            Assert.AreEqual(777, GetPrivateField(restored, "sum"));
            Assert.AreEqual(1, GetPrivateField(restored, "count"));
            Assert.AreEqual(now, restored.BucketStartTimestamp);
            Assert.AreEqual(10101, restored.MetricDefinitionId);
        }

        private long GetPrivateField(MetricAggregatorBufferV1 buffer, string fieldName)
        {
            var field = typeof(MetricAggregatorBufferV1).GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (long)field.GetValue(buffer);
        }
    }
}