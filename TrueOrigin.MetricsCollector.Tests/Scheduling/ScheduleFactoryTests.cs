using Common.Primitives.Log;
using Common.Test.Asserts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TrueOrigin.MetricsCollector.Configuration;

namespace TrueOrigin.MetricsCollector.Scheduling.Tests
{
    [TestClass]
    public class ScheduleFactoryTests
    {
        [TestMethod]
        public void StartTimeCalculatedCorrectly_WhenPeriodIsBelowMinute()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "00:00:05"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 10, 30, 10);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromSeconds(5);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectly_WhenPeriodIsBelowHour()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "00:11:05"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 10, 31, 45);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromMinutes(11).Add(TimeSpan.FromSeconds(5));
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectlyWithTimeSpecified_WhenPeriodIsBelowHour()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "10:00:00",
                Period = "00:11:05"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 10, 33, 15);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromMinutes(11).Add(TimeSpan.FromSeconds(5));
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectly_WhenPeriodIsBelowDay()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "04:11:05"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 12, 33, 15);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromHours(4).Add(TimeSpan.FromMinutes(11)).Add(TimeSpan.FromSeconds(5));
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectlyWithTimeSpecified_WhenPeriodIsBelowDay()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "06:00:00",
                Period = "04:11:05"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 14, 22, 10);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromHours(4).Add(TimeSpan.FromMinutes(11)).Add(TimeSpan.FromSeconds(5));
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectly_WhenPeriodIsOneDay()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "1.00:00:00"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 11, 00, 00, 00);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectlyWithTimeSpecified_WhenPeriodIsOneDay()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "15:00:00",
                Period = "1.00:00:00"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 15, 00, 00);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectly_WhenPeriodIsAboveDay()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "1.04:11:05"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 11, 4, 11, 5);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(1).Add(TimeSpan.FromHours(4)).Add(TimeSpan.FromMinutes(11)).Add(TimeSpan.FromSeconds(5));
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void StartTimeCalculatedCorrectlyWithTimeSpecified_WhenTimeIsInTheFuture()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "11:00:00",
                Period = "04:11:05"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 6, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 11, 00, 00);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromHours(4).Add(TimeSpan.FromMinutes(11)).Add(TimeSpan.FromSeconds(5));
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WithDailyScheduleWithDayOfWeekWithTime_StartsNextMatchingDate()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "06:00",
                Date = "Monday",
                Period = "Daily"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 0, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 16, 6, 0, 0);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WithWeeklyScheduleWithDayOfWeekWithTime_StartsNextMatchingDate()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "06:00",
                Date = "Monday",
                Period = "Weekly"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 0, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 16, 6, 0, 0);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(7);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WithBiweeklyScheduleWithDayOfWeekWithTime_StartsNextMatchingDate()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "06:00",
                Date = "Monday",
                Period = "Biweekly"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 0, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 16, 6, 0, 0);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(14);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WithDailyScheduleWithTime_StartsTodayIfBeforeTime()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "01:00:00",
                Period = "Daily"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 0, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = now.Date.AddHours(1);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WithDailyScheduleWithTime_StartsNextDayIfPassedTime()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "01:00:00",
                Period = "Daily"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 1, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = now.Date.AddDays(1).AddHours(1);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WithPeriodWithTime_Success()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "01:00:00",
                Period = "1.00:00:00"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = now.Date.AddDays(1).AddHours(1);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        [DataRow("Weekly", "Wednesday", 11, 7)]
        [DataRow("weekly", "Wednesday", 11, 7)]
        [DataRow("Weekly", "Wednesday", 11, 7)]
        [DataRow("Weekly", "wednesday", 11, 7)]
        [DataRow("Weekly", "Wed", 11, 7)]
        [DataRow("Weekly", "wed", 11, 7)]
        [DataRow("Weekly", "Thursday", 12, 7)]
        [DataRow("weekly", "Thursday", 12, 7)]
        [DataRow("Weekly", "Thursday", 12, 7)]
        [DataRow("Weekly", "thursday", 12, 7)]
        [DataRow("Weekly", "Thu", 12, 7)]
        [DataRow("Weekly", "thu", 12, 7)]
        [DataRow("Weekly", "Friday", 13, 7)]
        [DataRow("weekly", "Friday", 13, 7)]
        [DataRow("Weekly", "Friday", 13, 7)]
        [DataRow("Weekly", "friday", 13, 7)]
        [DataRow("Weekly", "Fri", 13, 7)]
        [DataRow("Weekly", "fri", 13, 7)]
        [DataRow("Weekly", "Saturday", 14, 7)]
        [DataRow("weekly", "Saturday", 14, 7)]
        [DataRow("Weekly", "Saturday", 14, 7)]
        [DataRow("Weekly", "saturday", 14, 7)]
        [DataRow("Weekly", "Sat", 14, 7)]
        [DataRow("Weekly", "sat", 14, 7)]
        [DataRow("Weekly", "Sunday", 15, 7)]
        [DataRow("weekly", "Sunday", 15, 7)]
        [DataRow("Weekly", "Sunday", 15, 7)]
        [DataRow("Weekly", "sunday", 15, 7)]
        [DataRow("Weekly", "Sun", 15, 7)]
        [DataRow("Weekly", "sun", 15, 7)]
        [DataRow("Weekly", "Monday", 16, 7)]
        [DataRow("weekly", "Monday", 16, 7)]
        [DataRow("Weekly", "Monday", 16, 7)]
        [DataRow("Weekly", "monday", 16, 7)]
        [DataRow("Weekly", "Mon", 16, 7)]
        [DataRow("Weekly", "mon", 16, 7)]
        [DataRow("Weekly", "Tuesday", 17, 7)]
        [DataRow("weekly", "Tuesday", 17, 7)]
        [DataRow("Weekly", "Tuesday", 17, 7)]
        [DataRow("Weekly", "tuesday", 17, 7)]
        [DataRow("Weekly", "Tue", 17, 7)]
        [DataRow("Weekly", "tue", 17, 7)]
        [DataRow("Daily", "Wednesday", 11, 1)]
        [DataRow("daily", "Wednesday", 11, 1)]
        [DataRow("Daily", "Wednesday", 11, 1)]
        [DataRow("Daily", "wednesday", 11, 1)]
        [DataRow("Daily", "Wed", 11, 1)]
        [DataRow("Daily", "wed", 11, 1)]
        [DataRow("Daily", "Thursday", 12, 1)]
        [DataRow("daily", "Thursday", 12, 1)]
        [DataRow("Daily", "Thursday", 12, 1)]
        [DataRow("Daily", "thursday", 12, 1)]
        [DataRow("Daily", "Thu", 12, 1)]
        [DataRow("Daily", "thu", 12, 1)]
        [DataRow("Daily", "Friday", 13, 1)]
        [DataRow("daily", "Friday", 13, 1)]
        [DataRow("Daily", "Friday", 13, 1)]
        [DataRow("Daily", "friday", 13, 1)]
        [DataRow("Daily", "Fri", 13, 1)]
        [DataRow("Daily", "fri", 13, 1)]
        [DataRow("Daily", "Saturday", 14, 1)]
        [DataRow("daily", "Saturday", 14, 1)]
        [DataRow("Daily", "Saturday", 14, 1)]
        [DataRow("Daily", "saturday", 14, 1)]
        [DataRow("Daily", "Sat", 14, 1)]
        [DataRow("Daily", "sat", 14, 1)]
        [DataRow("Daily", "Sunday", 15, 1)]
        [DataRow("daily", "Sunday", 15, 1)]
        [DataRow("Daily", "Sunday", 15, 1)]
        [DataRow("Daily", "sunday", 15, 1)]
        [DataRow("Daily", "Sun", 15, 1)]
        [DataRow("Daily", "sun", 15, 1)]
        [DataRow("Daily", "Monday", 16, 1)]
        [DataRow("daily", "Monday", 16, 1)]
        [DataRow("Daily", "Monday", 16, 1)]
        [DataRow("Daily", "monday", 16, 1)]
        [DataRow("Daily", "Mon", 16, 1)]
        [DataRow("Daily", "mon", 16, 1)]
        [DataRow("Daily", "Tuesday", 17, 1)]
        [DataRow("daily", "Tuesday", 17, 1)]
        [DataRow("Daily", "Tuesday", 17, 1)]
        [DataRow("Daily", "tuesday", 17, 1)]
        [DataRow("Daily", "Tue", 17, 1)]
        [DataRow("Daily", "tue", 17, 1)]
        [DataRow("Biweekly", "Wednesday", 11, 14)]
        [DataRow("biweekly", "Wednesday", 11, 14)]
        [DataRow("Biweekly", "Wednesday", 11, 14)]
        [DataRow("Biweekly", "wednesday", 11, 14)]
        [DataRow("Biweekly", "Wed", 11, 14)]
        [DataRow("Biweekly", "wed", 11, 14)]
        [DataRow("Biweekly", "Thursday", 12, 14)]
        [DataRow("biweekly", "Thursday", 12, 14)]
        [DataRow("Biweekly", "Thursday", 12, 14)]
        [DataRow("Biweekly", "thursday", 12, 14)]
        [DataRow("Biweekly", "Thu", 12, 14)]
        [DataRow("Biweekly", "thu", 12, 14)]
        [DataRow("Biweekly", "Friday", 13, 14)]
        [DataRow("biweekly", "Friday", 13, 14)]
        [DataRow("Biweekly", "Friday", 13, 14)]
        [DataRow("Biweekly", "friday", 13, 14)]
        [DataRow("Biweekly", "Fri", 13, 14)]
        [DataRow("Biweekly", "fri", 13, 14)]
        [DataRow("Biweekly", "Saturday", 14, 14)]
        [DataRow("biweekly", "Saturday", 14, 14)]
        [DataRow("Biweekly", "Saturday", 14, 14)]
        [DataRow("Biweekly", "saturday", 14, 14)]
        [DataRow("Biweekly", "Sat", 14, 14)]
        [DataRow("Biweekly", "sat", 14, 14)]
        [DataRow("Biweekly", "Sunday", 15, 14)]
        [DataRow("biweekly", "Sunday", 15, 14)]
        [DataRow("Biweekly", "Sunday", 15, 14)]
        [DataRow("Biweekly", "sunday", 15, 14)]
        [DataRow("Biweekly", "Sun", 15, 14)]
        [DataRow("Biweekly", "sun", 15, 14)]
        [DataRow("Biweekly", "Monday", 16, 14)]
        [DataRow("biweekly", "Monday", 16, 14)]
        [DataRow("Biweekly", "Monday", 16, 14)]
        [DataRow("Biweekly", "monday", 16, 14)]
        [DataRow("Biweekly", "Mon", 16, 14)]
        [DataRow("Biweekly", "mon", 16, 14)]
        [DataRow("Biweekly", "Tuesday", 17, 14)]
        [DataRow("biweekly", "Tuesday", 17, 14)]
        [DataRow("Biweekly", "Tuesday", 17, 14)]
        [DataRow("Biweekly", "tuesday", 17, 14)]
        [DataRow("Biweekly", "Tue", 17, 14)]
        [DataRow("Biweekly", "tue", 17, 14)]
        public void Create_WithPeriod_WithDate_WithTime_Success(string period, string date, int day, int periodDays)
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "01:00:00",
                Date = date,
                Period = period
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, day, 01, 00, 00, DateTimeKind.Utc);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromDays(periodDays);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WitSubDayPeriod_Success()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "01:00:00"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 11, 00, 00, DateTimeKind.Utc);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromHours(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WitSubDayPeriodWithTime_Success()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "15:00:00",
                Period = "01:00:00"
            };
            var factory = new ScheduleFactory(logger.Object);

            var now = new DateTime(2025, 06, 10, 10, 30, 0, DateTimeKind.Utc);
            var schedule = factory.Create(config, now);

            var expectedNextEpoch = new DateTime(2025, 06, 10, 15, 00, 00, DateTimeKind.Utc);
            var actualNextEpoch = CalculateEpochTime(schedule);
            Assert.AreEqual(expectedNextEpoch, actualNextEpoch);

            var expectedPeriod = TimeSpan.FromHours(1);
            var actualPeriod = CalculatePeriod(schedule, actualNextEpoch);
            Assert.AreEqual(expectedPeriod, actualPeriod);
        }

        [TestMethod]
        public void Create_WithDailyScheduleWithoutTime_ShouldThrow()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "Daily"
            };
            var factory = new ScheduleFactory(logger.Object);

            var message = "Invalid schedule config: Can't use 'Daily' Period without Time";
            ExceptionAssert.ThrowsException<InvalidConfigurationException>(() => factory.Create(config), message);
        }

        [TestMethod]
        [DataRow("Hourly")]
        [DataRow("111:00")]
        [DataRow("quite frequently")]
        public void Create_WithInvalidPeriod_ShouldThrow(string periodConfig)
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = periodConfig
            };
            var factory = new ScheduleFactory(logger.Object);

            var message = $"Invalid Period value provided: '{periodConfig}'";
            ExceptionAssert.ThrowsException<InvalidConfigurationException>(() => factory.Create(config), message);
        }

        [TestMethod]
        public void Create_WithWeeklyScheduleWithoutTime_ShouldThrow()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "Weekly"
            };
            var factory = new ScheduleFactory(logger.Object);

            var message = "Invalid schedule config: Can't use 'Weekly' Period without Time";
            ExceptionAssert.ThrowsException<InvalidConfigurationException>(() => factory.Create(config), message);
        }

        [TestMethod]
        public void Create_WithWeeklyScheduleWithoutDate_ShouldThrow()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "10:00:00",
                Period = "Weekly"
            };
            var factory = new ScheduleFactory(logger.Object);

            var message = "Invalid schedule config: Can't use 'Weekly' Period without Date";
            ExceptionAssert.ThrowsException<InvalidConfigurationException>(() => factory.Create(config), message);
        }

        [TestMethod]
        public void Create_WithBiweeklyScheduleWithoutTime_ShouldThrow()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Period = "Biweekly"
            };
            var factory = new ScheduleFactory(logger.Object);

            var message = "Invalid schedule config: Can't use 'Biweekly' Period without Time";
            ExceptionAssert.ThrowsException<InvalidConfigurationException>(() => factory.Create(config), message);
        }

        [TestMethod]
        public void Create_WithBiweeklyScheduleWithoutDate_ShouldThrow()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "10:00:00",
                Period = "Biweekly"
            };
            var factory = new ScheduleFactory(logger.Object);

            var message = "Invalid schedule config: Can't use 'Biweekly' Period without Date";
            ExceptionAssert.ThrowsException<InvalidConfigurationException>(() => factory.Create(config), message);
        }

        [TestMethod]
        public void Create_WithoutPeriod_ShouldThrow()
        {
            var logger = new Mock<ILogger>();
            var config = new ScheduleConfiguration()
            {
                Time = "01:00:00"
            };
            var factory = new ScheduleFactory(logger.Object);

            var message = "Invalid schedule config: Can't use schedule without Period specified";
            ExceptionAssert.ThrowsException<InvalidConfigurationException>(() => factory.Create(config), message);
        }

        private TimeSpan CalculatePeriod(Schedule schedule, DateTime nextEpoch)
        {
            schedule.Move(nextEpoch);
            var nextNextEpoch = CalculateEpochTime(schedule);

            return nextNextEpoch - nextEpoch;
        }

        private DateTime CalculateEpochTime(Schedule schedule)
        {
            var first = DateTime.MinValue.Ticks;
            var last = DateTime.MaxValue.Ticks;

            while (first < last)
            {
                var mid = first + ((last - first) / 2);

                if (schedule.IsDue(new DateTime(mid)))
                {
                    last = mid;
                }
                else
                {
                    first = mid + 1;
                }
            }

            return new DateTime(first);
        }
    }
}