using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Core.Ingestion;

namespace TrueOrigin.Client.Publishing
{
    internal class FilePublisher : IInitializable, IDisposable
    {
        private readonly byte[] HEADER = new byte[] { 8, 0, 0, 0, 0, 0, 0, 0 };
        private static readonly string IN_PROGRESS_EXTENSION = ".inprogress";
        private static readonly string READY_EXTENSION = ".ready";
        private static readonly string CRASH_EXTENSION = "_crash.ready";

        private readonly MetricsConfig config;
        private readonly ILogger logger;
        private readonly byte[] dataBuffer = new byte[4096];
        private readonly byte[] sizeBuffer = new byte[4];
        private readonly MetricDataBuilder orphanedFilesMetric = new();

        private FileStream? stream;
        private string inProgressFilePath = string.Empty;
        private int currentHour = 100;
        private int currentMinute = 100;
        private int currentSecond = 100;
        private volatile bool isDisposed = false;

        public FilePublisher(MetricsConfig config, ILogger logger)
        {
            this.config = config;
            this.logger = logger;

            orphanedFilesMetric.Reset(DateTime.UtcNow, 0, config.DefaultNamespace, "True Origin", ("instance", "Client File Publisher"), ("type", "Orphaned files"));
        }

        public async Task Publish(MetricDataBuilder metricsData, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (isDisposed)
            {
                await logger.LogWarningAsync($"Publish was called after the object was disposed", cancellationToken);
                return;
            }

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

                // TODO We might have to remove this if it hinders performance?
                // The fix should be some timer mechanism to flush it periodically,
                // but that introduces concurrency issues. Without the flush we can 
                // lose significant amount of data if the process crashes
                await stream.FlushAsync(cancellationToken);

                await logger.LogDebugAsync($"Wrote file with size {size}", cancellationToken);
            }
            catch (Exception ex)
            {
                await logger.LogErrorAsync($"Error while publishing metrics data.", ex, cancellationToken);
            }
        }

        public async Task InitAsync(CancellationToken cancellationToken)
        {
            if (!Directory.Exists(config.PublishFolderPath))
            {
                await logger.LogInfoAsync($"Metrics publish folder doesn't exist. Creating {config.PublishFolderPath}", cancellationToken);
                Directory.CreateDirectory(config.PublishFolderPath);
            }
            else
            {
                await CloseOrphanedFiles(cancellationToken);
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
            await stream.WriteAsync(HEADER, cancellationToken);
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

        private string CreateFilePath(DateTime utcNow)
        {
            currentHour = utcNow.Hour;
            currentMinute = utcNow.Minute;
            currentSecond = utcNow.Second;
            //if (config.IsDebugFileRotation)
            //{
                return Path.Combine(config.PublishFolderPath, $"{config.PublishFilePrefix}_{utcNow:yyyyMMdd_HHmmss_fff}{IN_PROGRESS_EXTENSION}");
            //}
            //else
            //{
            //    return Path.Combine(config.PublishFolderPath, $"{config.PublishFilePrefix}_{utcNow:yyyyMMdd_HHmm}{IN_PROGRESS_EXTENSION}");
            //}
        }

        private void CloseCurrentFile()
        {
            var oldStream = Interlocked.Exchange(ref stream, null!);
            oldStream?.Dispose();

            if (oldStream is null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(inProgressFilePath) && File.Exists(inProgressFilePath))
            {
                var readyFilePath = inProgressFilePath.Replace(IN_PROGRESS_EXTENSION, READY_EXTENSION);
                File.Move(inProgressFilePath, readyFilePath);
            }
        }

        private async Task CloseOrphanedFiles(CancellationToken cancellationToken)
        {
            // This should collect all ingestion files that were not properly closed during the last execution 
            // of the process
            var files = Directory.GetFiles(config.PublishFolderPath, $"*{IN_PROGRESS_EXTENSION}");
            orphanedFilesMetric.Reset(DateTime.UtcNow, files.LongLength);
            await Publish(orphanedFilesMetric, cancellationToken);
            
            foreach (var filePath in files)
            {
                await logger.LogInfoAsync($"Closing orphaned file: {filePath}", cancellationToken);
                var readyFilePath = filePath.Replace(IN_PROGRESS_EXTENSION, CRASH_EXTENSION);
                File.Move(filePath, readyFilePath);
            }
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }
            
            CloseCurrentFile();

            isDisposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
