namespace TrueOrigin.Core.Configuration
{
    public class ServerConfig
    {
        public IEnumerable<string> PublishFolderPaths { get; set; }
        public TimeSpan ProcessingLoopSleepTime { get; set; }
    }
}
