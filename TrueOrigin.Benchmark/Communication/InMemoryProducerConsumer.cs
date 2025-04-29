namespace TrueOrigin.Benchmark.Communication
{
    internal class InMemoryProducerConsumer : IPublisher, IConsumer
    {
        private Action<long>? callback;

        public Task Publish(long data, CancellationToken token)
        {
            //Console.WriteLine($"Publishing {data}");
            if (callback is null)
            {
                Console.WriteLine("Callback is null");
            }
            callback?.Invoke(data);
            return Task.CompletedTask;
        }

        public Task Run(Action<long> callback, ManualResetEventSlim readyEvent, CancellationToken token)
        {
            this.callback = callback;
            readyEvent.Set();
            while (!token.IsCancellationRequested)
            {
                Thread.Sleep(100);
            }
            return Task.CompletedTask;
        }
    }
}
