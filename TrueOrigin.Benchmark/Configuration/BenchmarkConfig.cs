namespace TrueOrigin.Benchmark.Configuration
{
    public class BenchmarkConfig : IBenchmarkConfig
    {
        public string HddBusFolder { get; set; } = @"D:\TrueOrigin\Bus";
        public string SsdBusFolder { get; set; } = @"C:\Users\Roberto\Downloads\Test";
    }
}
