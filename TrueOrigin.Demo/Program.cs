using System;
namespace TrueOrigin.Demo
{

    class Program
    {
        static void Main()
        {
            var store = new MetricStore("D:\\TrueOrigin\\Demo");

            // Insert a few sample metrics
            var now = DateTime.UtcNow;
            store.Insert(new MetricPoint("ServiceXY Errors", "NullReferenceException", now, 1));
            store.Insert(new MetricPoint("ServiceXY Errors", "NullReferenceException", now.AddMinutes(2), 1));
            store.Insert(new MetricPoint("ServiceXY Errors", "TimeoutException", now.AddMinutes(1), 1));
            store.Insert(new MetricPoint("ServiceXY Errors", "TimeoutException", now.AddMinutes(90), 1));

            // Query 1 day back, hourly buckets
            var result = store.Query(new MetricQuery
            {
                Topic = "ServiceXY Errors",
                From = now.AddDays(-1),
                To = now.AddHours(3),
                BucketSize = TimeSpan.FromHours(1),
                Aggregation = AggregationType.Count
            });

            foreach (var sub in result)
            {
                Console.WriteLine($"Subtopic: {sub.Key}");
                foreach (var (bucket, val) in sub.Value)
                {
                    Console.WriteLine($"  {bucket:yyyy-MM-dd HH:mm}: {val}");
                }
            }
        }
    }

}