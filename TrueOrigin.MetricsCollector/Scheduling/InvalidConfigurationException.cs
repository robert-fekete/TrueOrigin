namespace TrueOrigin.MetricsCollector.Scheduling
{
    internal class InvalidConfigurationException : Exception
    {
        public InvalidConfigurationException(string? message) : base(message)
        {
        }
    }
}
