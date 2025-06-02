namespace TrueOrigin.MetricsCollector.Utils
{
    internal class PlatformChecker
    {
        public bool IsWindows()
        {
            var platform = Environment.OSVersion.Platform;

            return platform == PlatformID.Win32NT;
        }
    }
}
