namespace TrueOrigin.Benchmark.Communication
{
    internal class FileConsumer : IConsumer
    {
        private readonly string busFolder;

        public FileConsumer(string busFolder)
        {
            this.busFolder = busFolder;
        }

        public async Task Run(Action<long> callback, ManualResetEventSlim consumerReadyEvent, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                if (!consumerReadyEvent.IsSet)
                {
                    consumerReadyEvent.Set();
                }
                await Consume(callback, token);
            }
        }

        private async Task Consume(Action<long> callback, CancellationToken token)
        {
            foreach(var path in Directory.GetFiles(busFolder))
            {
                try
                {
                    var data = await File.ReadAllTextAsync(path, token);
                    callback.Invoke(long.Parse(data));
                    File.Delete(path);
                }
                catch (IOException){}
                catch (TaskCanceledException)
                {
                    return;
                }
            }
        }
    }
}
