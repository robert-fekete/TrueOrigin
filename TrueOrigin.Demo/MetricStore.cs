using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TrueOrigin.Demo
{

    public class MetricStore
    {
        private readonly string _root;

        public MetricStore(string rootDirectory)
        {
            _root = rootDirectory;
            Directory.CreateDirectory(_root);
        }

        public void Insert(MetricPoint point)
        {
            var day = point.TimestampUtc.Date;
            string dir = Path.Combine(_root, point.Topic);
            Directory.CreateDirectory(dir);

            string file = Path.Combine(dir, $"{day:yyyyMMdd}.log");

            string line = $"{point.TimestampUtc:o}|{point.Subtopic}|{point.Value}";
            File.AppendAllLines(file, new[] { line });
        }

        public Dictionary<string, List<(DateTime, double)>> Query(MetricQuery query)
        {
            var result = new Dictionary<string, List<(DateTime, double)>>();

            DateTime current = query.From.Date;
            while (current <= query.To.Date)
            {
                string file = Path.Combine(_root, query.Topic, $"{current:yyyyMMdd}.log");
                if (File.Exists(file))
                {
                    foreach (var line in File.ReadAllLines(file))
                    {
                        var parts = line.Split('|');
                        if (parts.Length != 3) continue;

                        if (!DateTime.TryParse(parts[0], out var ts)) continue;
                        if (ts < query.From || ts > query.To) continue;

                        var sub = parts[1];
                        if (!double.TryParse(parts[2], out var value)) continue;

                        var bucket = new DateTime((ts.Ticks / query.BucketSize.Ticks) * query.BucketSize.Ticks, DateTimeKind.Utc);

                        if (!result.TryGetValue(sub, out var list))
                        {
                            list = new List<(DateTime, double)>();
                            result[sub] = list;
                        }

                        // Find existing bucket or create new
                        var found = list.FindIndex(x => x.Item1 == bucket);
                        if (found >= 0)
                        {
                            var existing = list[found];
                            var updated = Aggregate(query.Aggregation, existing.Item2, value, 1); // naive count 1
                            list[found] = (bucket, updated);
                        }
                        else
                        {
                            list.Add((bucket, value));
                        }
                    }
                }

                current = current.AddDays(1);
            }

            return result;
        }

        private double Aggregate(AggregationType type, double existing, double newValue, int count)
        {
            return type switch
            {
                AggregationType.Sum => existing + newValue,
                AggregationType.Min => Math.Min(existing, newValue),
                AggregationType.Max => Math.Max(existing, newValue),
                AggregationType.Count => existing + 1,
                AggregationType.Average => existing + newValue, // avg is done at display time
                _ => existing
            };
        }
    }

}
