using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Core;

namespace TrueOrigin.Client.Publishing
{
    internal class FilePublisher : IInitializable
    {
        private static readonly string IN_PROGRESS_EXTENSION = ".inprogress";
        private static readonly string READY_EXTENSION = ".ready";

        private readonly MetricsConfig config;
        private readonly ILogger logger;
        private readonly byte[] buffer = new byte[4096];

        private FileStream? stream;
        private string inProgressFilePath = string.Empty;
        private int currentHour = 100;
        private int currentMinute = 100;

        public FilePublisher(MetricsConfig config, ILogger logger)
        {
            this.config = config;
            this.logger = logger;
        }

        public async Task Publish(MetricDataBuffer dataBuffer, CancellationToken cancellationToken)
        {
            try
            {
                RotateFileIfNeeded();

                if (stream is null)
                {
                    throw new InvalidOperationException($"File stream is null after rotating");
                }

                var size = dataBuffer.Serialize(buffer);
                await stream.WriteAsync(buffer, 0, size, cancellationToken);

                await stream.FlushAsync(cancellationToken); // TODO We might have to remove this if it hinders performance?
                
                await logger.LogDebugAsync($"Wrote file with size {size}", cancellationToken);
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"Error while publishing metrics data.", ex, cancellationToken);
            }
        }

        private void RotateFileIfNeeded()
        {
            var utcNow = DateTime.UtcNow;
            if (utcNow.Hour == currentHour && utcNow.Minute == currentMinute)
            {
                return;
            }
            stream?.Dispose();

            if (File.Exists(inProgressFilePath))
            {
                var readyFilePath = inProgressFilePath.Replace(IN_PROGRESS_EXTENSION, READY_EXTENSION);
                File.Move(inProgressFilePath, readyFilePath);
            }

            inProgressFilePath = CreateFilePath(utcNow);
            stream = new FileStream(inProgressFilePath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        }

        private string CreateFilePath(DateTime utcNow)
        {
            currentHour = utcNow.Hour;
            currentMinute = utcNow.Minute;
            return Path.Combine(config.PublishFolderPath, $"{config.PublishFilePrefix}_{utcNow:yyyyMMdd_HHmm}{IN_PROGRESS_EXTENSION}");
        }

        public Task InitAsync(CancellationToken cancellationToken)
        {
            if (!Directory.Exists(config.PublishFolderPath))
            {
                Directory.CreateDirectory(config.PublishFolderPath);
            }

            return Task.CompletedTask;
        }
    }
}
