using System;

namespace TrueOrigin.Client.Publishing
{
    internal class ReportingTimer
    {
        private readonly TimeSpan interval;

        private DateTime nextReportingTime = DateTime.MinValue;

        public ReportingTimer(TimeSpan interval)
        {
            this.interval = interval;
        }

        public void Set()
        {
            nextReportingTime = DateTime.UtcNow.Add(interval);
        }

        public bool IsTime()
        {
            return DateTime.UtcNow >= nextReportingTime;
        }
    }
}
