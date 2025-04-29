namespace TrueOrigin.Benchmark.Communication
{
    internal class FilePublisher : IPublisher
    {
        private readonly string busFolder;
        private int iter = 1;

        public FilePublisher(string busFolder)
        {
            this.busFolder = busFolder;
        }

        public async Task Publish(long data, CancellationToken token)
        {
            var targetPath = Path.Combine(busFolder, $"f_{iter}.txt");
            iter++;
            await File.WriteAllTextAsync(targetPath, data.ToString(), token);
        }
    }
}
