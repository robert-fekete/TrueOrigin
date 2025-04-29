namespace TrueOrigin.Benchmark
{
    internal interface IConsumer
    {
        Task Run(Action<long> callback, ManualResetEventSlim consumerReadyEvent, CancellationToken token);
    }
}
