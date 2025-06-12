using Common.Primitives.Log;
using Common.Test.Asserts;
using Moq;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore.LifeCycle;
using TrueOrigin.Core.DataStore.PathResolution;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.Exceptions;
using TrueOrigin.Core.ObjectPool;

namespace TrueOrigin.IntegrationTests.DataStore.Validation
{
    [TestClass]
    public class SegmentFileValidatorTests
    {
        // Use https://web.imhex.werwolv.net/ to create test files
        // It has a bug, the file has to saved number of times before it takes effect
        public TestContext TestContext { get; set; }

        [TestMethod]
        public void ValidFile_ShouldReturnSuccess_WhenEmptyFile()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Correct_with_empty_file.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            var file = factory.GetSegmentFileObject(filePath, segmentFileDate);
        }

        [TestMethod]
        public void ValidFile_ShouldReturnSuccess_WhenSingleRecord()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Correct_with_one_record.bin");
            var segmentFileDate = new DateTime(2025, 05, 07, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            var file = factory.GetSegmentFileObject(filePath, segmentFileDate);
        }

        [TestMethod]
        public void ValidFile_ShouldReturnSuccess_WhenMultipleRecords()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Correct_with_multiple_buckets_and_metrics.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            var file = factory.GetSegmentFileObject(filePath, segmentFileDate);
        }

        [TestMethod]
        public void ValidFile_ShouldReturnSuccess_WhenSealed()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Correct_with_multiple_buckets_and_metrics_sealed.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            var file = factory.GetSegmentFileObject(filePath, segmentFileDate);
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenMetadataVersionIsIncorrect()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_metadata_incorrect_version.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                Assert.IsTrue(ex.Reason.StartsWith("Version number is invalid."));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenMetadataIsCommittedIsZero()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_metadata_incorrect_iscommited_zero.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Header is not committed";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenMetadataIsCommittedHasInvalidValue()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_metadata_incorrect_iscommited_invalid.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Header Is Committed field has an incorrect";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenMetadataIsSealedHasInvalidValue()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_metadata_incorrect_issealed_invalid.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Header Is Sealed field has incorrect value";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenMetadataIsSealed_IsSetForUnsealedFile()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_metadata_incorrect_issealed_is_one_for_unsealed_file.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Is Sealed is set for a file that is not sealed";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenMetadataIsSealed_IsNotSetForSealedFile()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_metadata_incorrect_issealed_is_zero_for_sealed_file.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Is Sealed is not set for a file that is sealed";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeaderTerminator_IsCorrupted()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_corrupted_header_terminator.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Couldn't find header terminator in file";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenPadding_IsCorrupted()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_corrupted_header_padding.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Header padding is corrupted. Garbage at 37";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_HasIncorrectSize()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_incorrect_size.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Header has an incorrect size";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_HasIncorrectRecordSizeValue()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_incorrect_record_size.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Record size is incorrect";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeaderLastBucketSize_IsDifferentThanFileDate_WhenUnsealedFile()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_incorrect_last_bucket_start_for_unsealed.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Last Bucket Start is incorrect: For Unsealed files ";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_WhenHeaderLastBucketSize_IsNotNextDay_WhenSealedFile()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_incorrect_last_bucket_start_for_sealed.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Last Bucket Start is incorrect: For Sealed files ";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_LastBucketOffsetIsNegative()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_incorrect_last_bucket_offset_smaller_than_header.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Last Bucket Offset is smaller than the";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_LastBucketOffsetIsBiggerThanFile()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_incorrect_last_bucket_offset_bigger_than_file_size.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Last Bucket Offset is larger than the file";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_LastBucketOffsetDoesntAlignWithRecords()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_last_bucket_offset_doesnt_align_with_records.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Last Bucket Offset is incorrect: Last bucket starts at 432 instead of 430";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_NumberOfItemsIsNegative()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_incorrect_no_records_in_last_bucket.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Number of Items in last bucket is";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenHeader_NumberOfItemsIsSmallerThanTheAmountOfRecordsInLastBucket()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_header_number_of_records_too_small.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Header", ex.FilePart);
                var expectedPrefix = "Inconsistent header fields. Last bucket offset + number of items should add up to the file size";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasOutOfOrderRecords()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_records_out_of_order.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Found a bucket start out of order at ";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasPartialRecord()
        {
            // Technically this file is double corrupted as I had to change the Last Bucket Offset to allow for the incomplete file size
            // We shouldn't have two types of errors in one file align this well, but I wanted to test the check
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_partial_recod.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Record at 480 has incorrect size:";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasRecordWithBucketStartThatDoesntMatchFileDate()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_records_bucket_start_doesnt_match_file_date.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Record at 48 has incorrect bucket start";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasBucketStartLargerThanLastBucketStart1()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_last_bucket_offset_is_incorrectly_pointing_inside_last_bucket.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Found a bucket start larger than Last Bucket Start";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasBucketStartLargerThanLastBucketStart2()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_record_bucket_start_larger_than_last_bucket.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Found a bucket start larger than Last Bucket Start";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasInvalidDimensionId()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_negative_metric_definition_id.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Metric dimensions id in record at 144";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasInconsistentMinMaxValues()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_inconsistent_min_max.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Min/Max in record at 192 is incorrect";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasInvalidCountValue()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_negative_count_value.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Count in record at 96 is incorrect:";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenSealedData_HasInconsistentMinMaxCountValues()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_sealed_data_inconsistent_min_max_count.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Sealed data", ex.FilePart);
                var expectedPrefix = "Inconsistent record at 144: count is zero,";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        [TestMethod]
        public void CorruptedFile_ShouldThrow_WhenLastBucket_HasMultipleDates()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "Corrupted_last_bucket_multiple_dates_in_last_bucket.bin");
            var segmentFileDate = new DateTime(2025, 05, 09, 0, 0, 0, DateTimeKind.Utc);
            var factory = CreateFactory();

            ExceptionAssert.ThrowsException<DataCorruptionException>(() => factory.GetSegmentFileObject(filePath, segmentFileDate), ex =>
            {
                Assert.AreEqual("Segment file", ex.FileType);
                Assert.AreEqual("Last bucket data", ex.FilePart);
                var expectedPrefix = "Found a bucket start that doesn't match the last bucket start at 480";
                Assert.AreEqual(expectedPrefix, ex.Reason.Substring(0, expectedPrefix.Length));
            });
        }

        private SegmentFileFactory CreateFactory()
        {
            var config = new MetricsStoreConfiguration
            {
                FileStorePath = Path.Combine(TestContext.TestRunDirectory, "TestData")
            };
            var logger = new Mock<ILogger>();
            var objectPool = new Mock<IObjectPool<MetricBucketBuffer>>();
            var pathSegmentService = new Mock<IPathSegmentService>();
            var pathSegmentCache = new PathSegmentCache(pathSegmentService.Object, logger.Object);
            var pathResolver = new SegmentFilePathResolver(config, pathSegmentCache);
            var fileFactory = new SegmentFileFactory(pathResolver, objectPool.Object, logger.Object);

            return fileFactory;
        }
    }
}
