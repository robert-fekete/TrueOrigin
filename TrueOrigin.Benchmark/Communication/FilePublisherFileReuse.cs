namespace TrueOrigin.Benchmark.Communication
{
    internal class FilePublisherFileReuse : IPublisher
    {
        private readonly string busFolder;
        private int iter = 1;
        private int total = 0;
        private int MAX_DATA = 1000;
        private string currentPath;
        private TextWriter? writer;
        private FileStream? stream;

        public FilePublisherFileReuse(string busFolder)
        {
            this.busFolder = busFolder;
            currentPath = Path.Combine(busFolder, $"fru_{iter}.txt");
            stream = new FileStream(currentPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            writer = new StreamWriter(stream);
        }

        public async Task Publish(long data, CancellationToken token)
        {
            if (stream == null)
            {
                stream = new FileStream(currentPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                writer = new StreamWriter(stream);
            }

            await writer.WriteLineAsync(data.ToString());
            total++;
            if (total == MAX_DATA)
            {
                total = 0;
                var beforePath = currentPath;
                var afterPath = Path.Combine(busFolder, $"fru_{iter}_d.txt");
                iter++;
                currentPath = Path.Combine(busFolder, $"fru_{iter}.txt");
                if (writer != null)
                {
                    writer.Dispose();
                    writer = null;
                }
                if (stream != null)
                {
                    stream.Dispose();
                    stream = null;
                }
                File.Move(beforePath, afterPath);
            }
        }
    }
}
