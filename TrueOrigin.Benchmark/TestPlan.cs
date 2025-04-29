using TrueOrigin.Benchmark.Communication;
using TrueOrigin.Benchmark.Configuration;

namespace TrueOrigin.Benchmark
{
    internal class TestPlan
    {
        private readonly string[] testCases;
        private readonly int iterations;
        private readonly int number;
        private readonly BenchmarkConfig config;
        private readonly Dictionary<string, TimeSpan> durations = new();

        public TestPlan(string[] testCases, int iterations, int number, BenchmarkConfig config)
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
                    var benchmark = Create(testCase);
                    var elapsed = benchmark.Run();
                    Console.WriteLine($"{i + 1}. {testCase}: {elapsed}");
                    if (!durations.ContainsKey(testCase))
                    {
                        durations[testCase] = new TimeSpan();
                    }
                    durations[testCase] = durations[testCase].Add(elapsed);
                }
            }

            foreach(var testCase in testCases)
            {
                //Console.WriteLine($"Total {testCase}: {durations[testCase]}");
                Console.WriteLine($"Avg. {testCase}: {durations[testCase] / iterations}");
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

                default:
                    throw new Exception($"Invalid test case name: {name}");
            }
        }
    }
}
