using System;

namespace TrueOrigin.Client.Configuration
{
    internal class MetricsConfig
    {
        public string PublishFolderPath { get; set; }
        public TimeSpan LoopSleepTime { get; set; }
    }
}
