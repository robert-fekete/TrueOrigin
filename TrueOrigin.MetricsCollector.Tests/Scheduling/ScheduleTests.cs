using Microsoft.VisualStudio.TestTools.UnitTesting;
using TrueOrigin.MetricsCollector.Scheduling;

namespace TrueOrigin.MetricsCollector.Tests.Scheduling
{
    [TestClass]
    public class ScheduleTests
    {
        [TestMethod]
        public void Test_ScheduleTrigger_Success()
        {
            var now = new DateTime(2025, 06, 12, 10, 00, 00, DateTimeKind.Utc);
            var schedule = new Schedule(now.AddMinutes(10), TimeSpan.FromHours(1));

            Assert.IsFalse(schedule.IsDue(now), $"Schedule shouldn't be due at {now}");
            now = now.AddMinutes(5);
            Assert.IsFalse(schedule.IsDue(now), $"Schedule shouldn't be due at {now}");
            now = now.AddMinutes(5);

            // First due time
            Assert.IsTrue(schedule.IsDue(now), $"Schedule should be due at {now}");
            schedule.Move(now);

            for (int i = 0; i < 11; i++)
            {
                now = now.AddMinutes(5);
                Assert.IsFalse(schedule.IsDue(now), $"Schedule shouldn't be due at {now}");
            }

            now = now.AddMinutes(5);
            Assert.IsTrue(schedule.IsDue(now), $"Schedule should be due at {now}");
        }
    }
}
