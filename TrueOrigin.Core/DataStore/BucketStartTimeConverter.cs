namespace TrueOrigin.Core.DataStore
{
    internal class BucketStartTimeConverter
    {
        public DateTime CalculateSegmentFileDate(DateTime timestamp)
        {
            return timestamp.Date;
        }

        public DateTime CalculateBucketStart(DateTime timestamp, BucketSize bucketSize)
        {
            switch (bucketSize)
            {
                case BucketSize.Size1m:
                    return new DateTime(timestamp.Year, timestamp.Month, timestamp.Day, timestamp.Hour, timestamp.Minute, 0);
                case BucketSize.Size5m:
                    return new DateTime(timestamp.Year, timestamp.Month, timestamp.Day, timestamp.Hour, timestamp.Minute / 5 * 5, 0);
                case BucketSize.Size1h:
                    return new DateTime(timestamp.Year, timestamp.Month, timestamp.Day, timestamp.Hour, 0, 0);
                case BucketSize.Size12h:
                    return new DateTime(timestamp.Year, timestamp.Month, timestamp.Day, timestamp.Hour / 12 * 12, 0, 0);
                case BucketSize.Size1d:
                    return new DateTime(timestamp.Year, timestamp.Month, timestamp.Day, 0, 0, 0);
                default:
                    throw new InvalidOperationException($"Unsupported bucket size: {bucketSize}");
            }
        }

        public int GetAveragingUnit(BucketSize bucketSize)
        {
            switch (bucketSize)
            {
                case BucketSize.Size1m:
                    return 1;
                case BucketSize.Size5m:
                    return 5;
                case BucketSize.Size1h:
                    return 60;
                case BucketSize.Size12h:
                    return 720;
                case BucketSize.Size1d:
                    return 1440;
                default:
                    throw new InvalidOperationException($"Unsupported bucket size: {bucketSize}");
            }
        }
    }
}
