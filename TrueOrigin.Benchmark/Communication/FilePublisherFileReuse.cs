namespace TrueOrigin.Benchmark.Communication
{
    internal class FilePublisherFileReuse : IPublisher
    {
        private readonly string busFolder;
        private int iter = 1;
        private int total = 0;
        private int MAX_DATA = 1000;
        private string currentPath;

        public FilePublisherFileReuse(string busFolder)
        {
            this.busFolder = busFolder;
            currentPath = Path.Combine(busFolder, $"fru_{iter}.txt");
        }

        public async Task Publish(long data, CancellationToken token)
        {
            await File.AppendAllTextAsync(currentPath, $"{data}\n", token);
            total++;
            if (total == MAX_DATA)
            {
                total = 0;
                var afterPath = Path.Combine(busFolder, $"fru_{iter}_d.txt");
                File.Move(currentPath, afterPath);
                iter++;
                currentPath = Path.Combine(busFolder, $"fru_{iter}.txt");
            }
        }
    }
}
