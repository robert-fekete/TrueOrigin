using System;

namespace TrueOrigin.Client.Configuration
{
    internal class MetricsConfig
    {
        public string PublishFolderPath { get; set; }
        public string PublishFilePrefix { get; set; }
        public string DefaultNamespace { get; set; }
        public bool IsDebugFileRotation { get; set; }
        public TimeSpan QueueSizeReportingInterval { get; set; }
        public TimeSpan LoopSleepTime { get; set; }
    }
}
