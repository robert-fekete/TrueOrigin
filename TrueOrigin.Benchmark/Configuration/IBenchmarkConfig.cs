namespace TrueOrigin.Benchmark.Configuration
{
    public interface IBenchmarkConfig
    {
        string SsdBusFolder { get; set; }
        string HddBusFolder { get; set; }
    }
}