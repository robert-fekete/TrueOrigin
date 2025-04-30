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
            var day = point.TimestampUtc;
            string dir = Path.Combine(_root, point.Topic);
            Directory.CreateDirectory(dir);

            string file = Path.Combine(dir, $"{day:yyyyMMddHHmm}.log");
            var aggregators = ReadAggregators(file);

            if (!aggregators.ContainsKey(point.Subtopic))
            {
                aggregators.Add(point.Subtopic, new MetricAggregator(point.TimestampUtc, point.Value, point.Value, point.Value, 1));
            }
            else
            {
                aggregators[point.Subtopic].Add(point.Value);
            }

            var lines = new List<string>();
            foreach (var key in aggregators.Keys)
            {
                var line = aggregators[key].Serialize(key);
                lines.Add(line);
            }
            File.WriteAllLines(file, lines);
        }

        public Dictionary<string, List<(DateTime, double)>> Query(MetricQuery query)
        {
            var result = new Dictionary<string, List<(DateTime, double)>>();

            DateTime current = query.From;
            while (current <= query.To)
            {
                string file = Path.Combine(_root, query.Topic, $"{current:yyyyMMddHHmm}.log");
                if (File.Exists(file))
                {
                    var aggregators = ReadAggregators(file);
                    foreach(var subTopic in aggregators.Keys)
                    {
                        if (!result.TryGetValue(subTopic, out var list))
                        {
                            list = new List<(DateTime, double)>();
                            result[subTopic] = list;
                        }

                        result[subTopic].Add((aggregators[subTopic].timestamp, aggregators[subTopic].Get(query.Aggregation)));
                    }
                }

                current = current.AddMinutes(1);
            }

            return result;
        }

        private static Dictionary<string, MetricAggregator> ReadAggregators(string file)
        {
            var aggregators = new Dictionary<string, MetricAggregator>();
            if (File.Exists(file))
            {
                foreach (var line in File.ReadAllLines(file))
                {
                    var parts = line.Split('|');
                    var timestamp = parts[0];
                    var subtopic = parts[1];
                    var min = double.Parse(parts[2]);
                    var max = double.Parse(parts[3]);
                    var sum = double.Parse(parts[4]);
                    var count = int.Parse(parts[5]);
                    aggregators.Add(subtopic, new MetricAggregator(DateTime.Parse(timestamp), min, max, sum, count));
                }
            }

            return aggregators;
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
