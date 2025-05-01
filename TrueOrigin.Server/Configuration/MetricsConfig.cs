using System;
using System.Collections.Generic;

namespace TrueOrigin.Server.Configuration
{
    public class MetricsConfig
    {
        public IEnumerable<string> PublishFolderPaths { get; set; }
        public TimeSpan ProcessingLoopSleepTime { get; set; }
    }
}
