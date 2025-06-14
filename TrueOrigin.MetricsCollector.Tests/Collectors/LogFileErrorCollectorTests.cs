using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.MetricsCollector.Configuration;

namespace TrueOrigin.MetricsCollector.Collectors.Tests
{
    [TestClass]
    public class LogFileErrorCollectorTests
    {
        [TestMethod]
        public async Task Test_Collection()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData");
            var description = new MetricDescription()
            {
                DimensionName = "Log Name",
                Name = "Log Errors",
                Namespace = "StockGPT"
            };
            var instance = new InstanceConfiguration()
            {
                Dimension = "stockgpt",
                Value = filePath
            };
            var logger = new Mock<ILogger>();
            var now = new DateTime(2025, 06, 14, 05, 00, 00, DateTimeKind.Utc);
            var collector = new LogFileErrorCollector(description, new[] { instance }, TimeSpan.FromDays(1), logger.Object);

            var expectedData = new List<MetricData>()
            {
                new MetricData(new DateTime(2025, 06, 13, 05, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 05, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 06, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 06, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 07, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 07, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 08, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 08, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 09, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 09, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 10, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 10, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 11, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 11, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 12, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 12, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 13, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 13, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 14, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 14, 00, 00, DateTimeKind.Utc), 0, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 15, 00, 00, DateTimeKind.Utc), 36, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 15, 00, 00, DateTimeKind.Utc), 18, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 16, 00, 00, DateTimeKind.Utc), 141, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 16, 00, 00, DateTimeKind.Utc), 141, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 17, 00, 00, DateTimeKind.Utc), 157, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 17, 00, 00, DateTimeKind.Utc), 156, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 18, 00, 00, DateTimeKind.Utc), 80, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 18, 00, 00, DateTimeKind.Utc), 78, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 19, 00, 00, DateTimeKind.Utc), 182, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 19, 00, 00, DateTimeKind.Utc), 180, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 20, 00, 00, DateTimeKind.Utc), 182, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 20, 00, 00, DateTimeKind.Utc), 180, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
                new MetricData(new DateTime(2025, 06, 13, 21, 00, 00, DateTimeKind.Utc), 181, "StockGPT", "Log Errors", "log name:stockgpt;level:warning"),
                new MetricData(new DateTime(2025, 06, 13, 21, 00, 00, DateTimeKind.Utc), 180, "StockGPT", "Log Errors", "log name:stockgpt;level:error"),
            };
            var data = await collector.CollectMetrics(now, CancellationToken.None);
            CollectionAssert.AreEquivalent(expectedData.Select(m => m.ToString()).ToArray(), data.Select(m => m.ToString()).ToArray());
        }
    }
}