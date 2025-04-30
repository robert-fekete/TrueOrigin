using TrueOrigin.Benchmark.Configuration;

namespace TrueOrigin.Benchmark
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var maybe = 1000000;
            var config = new BenchmarkConfig();
            var testPlan = new TestPlan(new[] { /*"Baseline", "HddFileReuse", "SsdFileReuse",*/  "UdpConnectionReuse" }, 5, 100000, config);
            testPlan.Run();
        }
    }
}