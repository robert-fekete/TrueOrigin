using Common.Primitives.Log;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.IntegrationTests.Helpers;

namespace TrueOrigin.Core.DataStore.Tests
{
    [TestClass]
    public class MetricReaderTests
    {
        [TestMethod]
        public async Task GetBuckets_ShouldReturnItemsInRange_WhenCalledWithStartIndexSmallerThanFromIndex()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            var result = await sut.GetBuckets(from.AddMinutes(60), from.AddMinutes(120), 0, 10, CancellationToken.None);

            CollectionAssert.AreEquivalent(buckets[6..13], result.Item1.ToArray());
            Assert.AreEqual(13, result.EndIndex);
        }

        [TestMethod]
        public async Task GetBuckets_ShouldReturnOnlyAsManyResulsAsLimit_WhenCalledWithPagingInformation()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            var result = await sut.GetBuckets(from.AddMinutes(60), from.AddMinutes(120), 0, 2, CancellationToken.None);

            CollectionAssert.AreEquivalent(buckets[6..8], result.Item1.ToArray());
            Assert.AreEqual(8, result.EndIndex);
        }

        [TestMethod]
        public async Task GetBuckets_ShouldReturnEmptyArray_WhenCalledWithStartIndexPointingAtEndOfFile()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => i >= dates.Length ? new DateTime[0] : dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);
            reader.Setup(r => r.Length).Returns(buckets.Length);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            var result = await sut.GetBuckets(from.AddMinutes(60), to, 145, 10, CancellationToken.None);

            CollectionAssert.AreEquivalent(new MetricBucketBuffer[0], result.Item1.ToArray());
            Assert.AreEqual(buckets.Length, result.EndIndex);
        }

        [TestMethod]
        public async Task GetBuckets_ShouldReturnResultsRespectingStartIndex_WhenCalledWithStartIndexBiggerThanFromIndex()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => i >= dates.Length ? new DateTime[0] : dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);
            reader.Setup(r => r.Length).Returns(buckets.Length);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            var result = await sut.GetBuckets(from.AddMinutes(60), from.AddMinutes(120), 10, 10, CancellationToken.None);

            CollectionAssert.AreEquivalent(buckets[10..13], result.Item1.ToArray());
            Assert.AreEqual(13, result.EndIndex);
        }

        [TestMethod]
        public async Task GetBuckets_ShouldReturnAllResults_WhenHavingMultiplePages()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => i >= dates.Length ? new DateTime[0] : dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);
            reader.Setup(r => r.Length).Returns(buckets.Length);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            var results = new List<MetricBucketBuffer>();
            var lastIndex = 0;
            var isDone = false;
            while (!isDone) 
            {
                var result = await sut.GetBuckets(from.AddMinutes(20), from.AddMinutes(600), lastIndex, 2, CancellationToken.None);
                results.AddRange(result.Item1);
                isDone = result.EndIndex == lastIndex;
                lastIndex = result.EndIndex;
            }

            CollectionAssert.AreEquivalent(buckets[2..61], results);
            Assert.AreEqual(61, lastIndex);
        }

        //[TestMethod]
        //public async Task GetBuckets_ShouldReturnAllResults_WhenPageStopsAtEndOfASegmentFile()
        //{
        //    Assert.Fail();
        //}

        [TestMethod]
        public async Task GetBuckets_ShouldReturnAllResults_WhenNoPagingInfoIsProvided()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            var result = await sut.GetBuckets(from.AddMinutes(60), from.AddMinutes(120), CancellationToken.None);

            CollectionAssert.AreEquivalent(buckets[6..13], result.ToArray());
        }

        [TestMethod]
        public async Task GetBuckets_ShouldThrow_WhenObjectIsDisposed()
        {
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            sut.Dispose();

            await AssertUtils.ThrowsException<ObjectDisposedException>(async () => await sut.GetBuckets(DateTime.Now, DateTime.Now, CancellationToken.None), ex => { });
        }

        [TestMethod]
        public async Task IsDone_ShouldReturnTrue_WhenIndexIsLast()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);
            reader.Setup(r => r.IsIndexOutOfFile(It.IsAny<int>())).Returns<int>(i => i >= buckets.Length);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);

            Assert.IsTrue(sut.IsDone(145), "IsDone returned False for the last element");
            Assert.IsTrue(sut.IsDone(200), "IsDone returned False for index higher than length");
        }

        [TestMethod]
        public async Task IsDone_ShouldReturnFalse_WhenIndexIsNotLast()
        {
            var from = new DateTime(2025, 05, 10, 00, 00, 00);
            var to = new DateTime(2025, 05, 11, 00, 00, 00);
            (var buckets, var dates) = CreateData(from, to);
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();
            reader.Setup(r => r.ReadBucketStartDates(It.IsAny<int>())).Returns<int>(i => dates[i..]);
            reader.Setup(r => r.ReadBuckets(It.IsAny<int>())).Returns<int>(i => buckets[i..]);
            reader.Setup(r => r.IsIndexOutOfFile(It.IsAny<int>())).Returns<int>(i => i >= buckets.Length);

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);

            Assert.IsFalse(sut.IsDone(0), "IsDone returned True for valid index");
            Assert.IsFalse(sut.IsDone(10), "IsDone returned True for valid index");
            Assert.IsFalse(sut.IsDone(140), "IsDone returned True for valid index");
        }

        [TestMethod]
        public async Task Dispose_ShouldDisposeLeaseAndReader()
        {
            var logger = new Mock<ILogger>();
            var lease = new Mock<IDisposable>();
            var reader = new Mock<ISegmentFileMmfReader>();

            var sut = new MetricReader(lease.Object, reader.Object, logger.Object);
            sut.Dispose();

            lease.Verify(l => l.Dispose(), Times.Once);
            reader.Verify(r => r.Dispose(), Times.Once);
        }

        public (MetricBucketBuffer[], DateTime[]) CreateData(DateTime from, DateTime to)
        {
            var buckets = new List<MetricBucketBuffer>();
            var dates = new List<DateTime>();

            var iter = from;
            while(iter <= to)
            {
                var bucket = new MetricBucketBuffer();
                bucket.Reset(iter, 1);
                buckets.Add(bucket);

                dates.Add(iter);

                iter = iter.AddMinutes(10);
            }

            return (buckets.ToArray(), dates.ToArray());
        }
    }
}
