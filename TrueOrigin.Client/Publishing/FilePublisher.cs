using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System;
using System.Buffers.Binary;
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
        private readonly Timer rotationTimer;
        private readonly byte[] dataBuffer = new byte[4096];
        private readonly byte[] sizeBuffer = new byte[4];

        private FileStream? stream;
        private string inProgressFilePath = string.Empty;
        private int currentHour = 100;
        private int currentMinute = 100;
        private int currentSecond = 100;

        public FilePublisher(MetricsConfig config, ILogger logger)
        {
            this.config = config;
            this.logger = logger;
        }

        public async Task Publish(MetricDataBuffer metricsData, CancellationToken cancellationToken)
        {
            try
            {
                await RotateFileIfNeeded(cancellationToken);

                if (stream is null)
                {
                    throw new InvalidOperationException($"File stream is null after rotating");
                }

                await logger.LogTraceAsync($"Serializing data point: {metricsData}", cancellationToken);
                var size = metricsData.Serialize(dataBuffer);
                BinaryPrimitives.WriteInt32BigEndian(sizeBuffer, size);
                await stream.WriteAsync(sizeBuffer, 0, 4, cancellationToken);
                await stream.WriteAsync(dataBuffer, 0, size, cancellationToken);

                await stream.FlushAsync(cancellationToken); // TODO We might have to remove this if it hinders performance?
                
                await logger.LogDebugAsync($"Wrote file with size {size}", cancellationToken);
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"Error while publishing metrics data.", ex, cancellationToken);
            }
        }

        private async Task RotateFileIfNeeded(CancellationToken cancellationToken)
        {
            var utcNow = DateTime.UtcNow;
                if (!IsRotationNeeded(utcNow))
            {
                    await logger.LogTraceAsync($"Ingestion file rotation is not needed", cancellationToken);
                return;
            }

                await logger.LogDebugAsync($"Rotating metrics ingestion file", cancellationToken);
                CloseCurrentFile();

                inProgressFilePath = CreateFilePath(utcNow);
                stream = new FileStream(inProgressFilePath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        private void CloseCurrentFile()
        {
            // TODO: We should call this function when the process stops/crashes, to close off the current file
            // Note: We probably need to use some _crash suffix for the file, otherwise when the process restarts
            // in the same minute it will try to use the same file name and there might be clashes
            stream?.Dispose();
            stream = null;

            if (File.Exists(inProgressFilePath))
            {
                var readyFilePath = inProgressFilePath.Replace(IN_PROGRESS_EXTENSION, READY_EXTENSION);
                File.Move(inProgressFilePath, readyFilePath);
            }
        }

        private string CreateFilePath(DateTime utcNow)
        {
            currentHour = utcNow.Hour;
            currentMinute = utcNow.Minute;
            currentSecond = utcNow.Second;
            if (config.IsDebugFileRotation)
            {
                return Path.Combine(config.PublishFolderPath, $"{config.PublishFilePrefix}_{utcNow:yyyyMMdd_HHmmss}{IN_PROGRESS_EXTENSION}");
            }
            else
            {
            return Path.Combine(config.PublishFolderPath, $"{config.PublishFilePrefix}_{utcNow:yyyyMMdd_HHmm}{IN_PROGRESS_EXTENSION}");
        }
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            if (!Directory.Exists(config.PublishFolderPath))
            {
                await logger.LogInfoAsync($"Metrics publish folder doesn't exist. Creating {config.PublishFolderPath}", cancellationToken);
                Directory.CreateDirectory(config.PublishFolderPath);
            }
        }

        private bool IsRotationNeeded(DateTime utcNow)
        {
            if (utcNow.Hour == currentHour && utcNow.Minute == currentMinute)
            {
                if (!config.IsDebugFileRotation)
                {
                    // If seconds rotation is disabled we don't need to rotate
                    return false;
                }
                else
                {
                    if (utcNow.Second == currentSecond)
                    {
                        // If seconds rotation is enabled, but we are in the same second then we don't need to rotate
                    return false;
        }
            else
            {
                        // We need to rotate
                        return true;
                    }
                }
            }
            else
            {
                // Hour or minute is different, we need to rotate
                return true;
            }
        }
    }
}
