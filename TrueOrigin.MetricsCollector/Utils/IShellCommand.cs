namespace TrueOrigin.MetricsCollector.Utils
{
    internal interface IShellCommand
    {
        Task<(string Output, string Error)> Run(string executable, string argumentsTemplate, CancellationToken cancellationToken, params string[] paths);
        string TransformPathToLinux(string windowsPath);
    }
}