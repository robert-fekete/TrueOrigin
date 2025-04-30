using TrueOrigin.Benchmark.Configuration;

namespace TrueOrigin.Benchmark
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var maybe = 1000000;
            var config = new BenchmarkConfigProd();
            var testPlan = new TestPlan(new[] { "Baseline", "HddFileReuse", "SsdFileReuse", /*"UdpConnectionReuse",*/ "TcpConnectionReuse" }, 5, 10000, config);
            testPlan.Run();
        }
    }
}