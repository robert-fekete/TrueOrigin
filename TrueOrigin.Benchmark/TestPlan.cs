using TrueOrigin.Benchmark.Communication;
using TrueOrigin.Benchmark.Configuration;

namespace TrueOrigin.Benchmark
{
    internal class TestPlan
    {
        private readonly string[] testCases;
        private readonly int iterations;
        private readonly int number;
        private readonly IBenchmarkConfig config;
        private readonly Dictionary<string, TimeSpan> publishDurations = new();
        private readonly Dictionary<string, TimeSpan> totalDurations = new();

        public TestPlan(string[] testCases, int iterations, int number, IBenchmarkConfig config)
        {
            this.testCases = testCases;
            this.iterations = iterations;
            this.number = number;
            this.config = config;
        }

        public void Run()
        {
            for(int i = 0; i < iterations; i++)
            {
                foreach(var testCase in testCases)
                {
                    //Console.WriteLine($"Creating benchmark for {testCase}");
                    using (var benchmark = Create(testCase))
                    {
                        var elapsedTimes = benchmark.Run();
                        Console.WriteLine($"{i + 1}. {testCase}: {elapsedTimes.PublishTime}/{elapsedTimes.TotalTime}");
                        if (!publishDurations.ContainsKey(testCase))
                        {
                            publishDurations[testCase] = new TimeSpan();
                        }
                        publishDurations[testCase] = publishDurations[testCase].Add(elapsedTimes.PublishTime);
                        if (!totalDurations.ContainsKey(testCase))
                        {
                            totalDurations[testCase] = new TimeSpan();
                        }
                        totalDurations[testCase] = totalDurations[testCase].Add(elapsedTimes.TotalTime);
                    }
                }
            }

            foreach(var testCase in testCases)
            {
                //Console.WriteLine($"Total {testCase}: {durations[testCase]}");
                Console.WriteLine($"Avg. {testCase}: {publishDurations[testCase] / iterations}/{totalDurations[testCase] / iterations}");
            }
        }

        public Benchmark Create(string name)
        {
            switch (name)
            {
                case "Baseline":
                    {
                        var baseline = new InMemoryProducerConsumer();
                        var benchmark = new Benchmark(baseline, baseline, number);
                        return benchmark;
                    }
                case "HddFile":
                    {
                        var publisher = new FilePublisher(config.HddBusFolder);
                        var consumer = new FileConsumer(config.HddBusFolder);
                        var benchmark = new Benchmark(publisher, consumer, number);
                        return benchmark;
                    }
                case "HddFileReuse":
                    {
                        var publisher = new FilePublisherFileReuse(config.HddBusFolder);
                        var consumer = new FileConsumerFileReuse(config.HddBusFolder);
                        var benchmark = new Benchmark(publisher, consumer, number);
                        return benchmark;
                    }
                case "SsdFile":
                    {
                        var publisher = new FilePublisher(config.SsdBusFolder);
                        var consumer = new FileConsumer(config.SsdBusFolder);
                        var benchmark = new Benchmark(publisher, consumer, number);
                        return benchmark;
                    }
                case "SsdFileReuse":
                    {
                        var publisher = new FilePublisherFileReuse(config.SsdBusFolder);
                        var consumer = new FileConsumerFileReuse(config.SsdBusFolder);
                        var benchmark = new Benchmark(publisher, consumer, number);
                        return benchmark;
                    }
                case "UdpConnectionReuse":
                    {
                        var port = 34568;
                        var publisher = new UdpPublisher(port);
                        var consumer = new UdpConsumer(port);
                        var benchmark = new Benchmark(publisher, consumer, number);
                        return benchmark;
                    }
                case "TcpConnectionReuse":
                    {
                        var port = 34568;
                        var publisher = new TcpPublisher(port);
                        var consumer = new TcpConsumer(port);
                        var benchmark = new Benchmark(publisher, consumer, number);
                        return benchmark;
                    }
                default:
                    throw new Exception($"Invalid test case name: {name}");
            }
        }
    }
}
