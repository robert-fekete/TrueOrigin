namespace TrueOrigin.Benchmark.Communication
{
    internal class FileConsumerFileReuse : IConsumer
    {
        private readonly string busFolder;

        public FileConsumerFileReuse(string busFolder)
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
                    if (!path.EndsWith("_d.txt"))
                    {
                        continue;
                    }
                    var data = await File.ReadAllLinesAsync(path, token);
                    foreach(var line in data)
                    {
                        callback.Invoke(long.Parse(line));
                    }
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
