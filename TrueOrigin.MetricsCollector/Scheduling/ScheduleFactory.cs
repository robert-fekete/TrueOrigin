using Common.Primitives.Log;
using TrueOrigin.MetricsCollector.Configuration;

namespace TrueOrigin.MetricsCollector.Scheduling
{
    internal class ScheduleFactory
    {
        private readonly ILogger logger;

        public ScheduleFactory(ILogger logger)
        {
            this.logger = logger;
        }

        public Schedule Create(ScheduleConfiguration schedule)
        {
            return Create(schedule, DateTime.UtcNow);
        }

        internal Schedule Create(ScheduleConfiguration schedule, DateTime utcNow)
        {
            ThrowIfInvalid(schedule);

            var period = ParsePeriod(schedule.Period!);
            var time = ParseTime(schedule.Time, period, utcNow);
            var date = ParseDate(schedule.Date, period, time, utcNow);

            var start = new DateTime(date.Ticks + time.Ticks, DateTimeKind.Utc);
            if (start < utcNow)
            {
                start = start.Add(period);
            }

            logger.LogDebug($"First collection at {start} (with loop of {period})");
            return new Schedule(start, period);
        }

        public TimeSpan ParsePeriod(string periodConfig)
        {
            var rawPeriod = periodConfig.ToLower();
            if (rawPeriod == "daily")
            {
                return TimeSpan.FromDays(1);
            }
            else if (rawPeriod == "weekly")
            {
                return TimeSpan.FromDays(7);
            }
            else if (rawPeriod == "biweekly")
            {
                return TimeSpan.FromDays(14);
            }
            else
            {
                if (!TimeSpan.TryParse(periodConfig, out var period))
                {
                    throw new InvalidConfigurationException($"Invalid Period value provided: '{periodConfig}'");
                }
                else
                {
                    return period;
                }
            }
        }

        private TimeSpan ParseTime(string? timeConfig, TimeSpan period, DateTime now)
        {
            TimeSpan reference = TimeSpan.Zero; // Consider today 00:00 as reference, if time is not specified
            if (timeConfig is not null)
            {
                if (!TimeSpan.TryParse(timeConfig, out var time))
                {
                    throw new InvalidConfigurationException($"Invalid Time value provided: '{timeConfig}'");
                }
                else
                {
                    reference = time;
                }
            }

            if (reference > now.TimeOfDay)
            {
                return reference;
            }

            var periodSeconds = (int)period.TotalSeconds;
            var secondsSinceReference = (int)(now.TimeOfDay - reference).TotalSeconds;
            var fullPeriodSecondsSinceReference = (secondsSinceReference / periodSeconds) * periodSeconds;
            return TimeSpan.FromSeconds(fullPeriodSecondsSinceReference) + reference;
        }

        private DateTime ParseDate(string? dateConfig, TimeSpan period, TimeSpan time, DateTime now)
        {
            if (dateConfig is null)
            {
                return now.Date;
            }

            var dayOfWeek = ParseDayOfWeek(dateConfig);
            var iter = time >= now.TimeOfDay ? now.Date : now.Date.AddDays(1);
            while(iter.DayOfWeek != dayOfWeek)
            {
                iter = iter.AddDays(1);
            }

            return iter;
        }

        private DayOfWeek ParseDayOfWeek(string dateConfig)
        {
            var rawDate = dateConfig.ToLower();
            switch (rawDate)
            {
                case "monday":
                case "mon":
                    return DayOfWeek.Monday;
                case "tuesday":
                case "tue":
                    return DayOfWeek.Tuesday;
                case "wednesday":
                case "wed":
                    return DayOfWeek.Wednesday;
                case "thursday":
                case "thur":
                case "thu":
                    return DayOfWeek.Thursday;
                case "friday":
                case "fri":
                    return DayOfWeek.Friday;
                case "saturday":
                case "sat":
                    return DayOfWeek.Saturday;
                case "sunday":
                case "sun":
                    return DayOfWeek.Sunday;
                default:
                    throw new InvalidConfigurationException($"Invalid Date value provided: '{dateConfig}'");
            }
        }

        private void ThrowIfInvalid(ScheduleConfiguration schedule)
        {
            if (schedule.Period is null)
            {
                throw new InvalidConfigurationException("Invalid schedule config: Can't use schedule without Period specified");
            }

            var namedPeriods = new[] { "Daily", "Weekly", "Biweekly" };
            foreach (var period in  namedPeriods)
            {
                if (schedule.Period.ToLower() == period.ToLower() && schedule.Time is null)
                {
                    throw new InvalidConfigurationException($"Invalid schedule config: Can't use '{period}' Period without Time");
                }
            }

            var namedWeeklyPeriods = new[] { "Weekly", "Biweekly" };
            foreach (var period in namedWeeklyPeriods)
            {
                if (schedule.Period.ToLower() == period.ToLower() && schedule.Date is null)
                {
                    throw new InvalidConfigurationException($"Invalid schedule config: Can't use '{period}' Period without Date");
                }
            }
        }
    }
}