namespace TrueOrigin.Benchmark
{
    internal interface IPublisher
    {
        Task Publish(long data, CancellationToken token);
    }
}
