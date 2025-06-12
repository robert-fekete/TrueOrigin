namespace TrueOrigin.MetricsCollector.Scheduling
{
    internal class Schedule
    {
        private readonly TimeSpan period;
        private DateTime nextEpoch;

        public Schedule(DateTime scheduleStart, TimeSpan period)
        {
            this.nextEpoch = scheduleStart;
            this.period = period;
        }

        public bool IsDue(DateTime now)
        {
            return now >= nextEpoch;
        }

        public void Move(DateTime now)
        {
            while(nextEpoch <= now)
            {
                nextEpoch = nextEpoch.Add(period);
            }
        }
    }
}
