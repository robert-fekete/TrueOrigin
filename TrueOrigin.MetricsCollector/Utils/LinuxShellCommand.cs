using Common.Core.Shell;
using Common.Primitives.Log;

namespace TrueOrigin.MetricsCollector.Utils
{
    internal class LinuxShellCommand : IShellCommand
    {
        private readonly PlatformChecker platformChecker;
        private readonly ILogger logger;

        public LinuxShellCommand(PlatformChecker platformChecker, ILogger logger)
        {
            this.platformChecker = platformChecker;
            this.logger = logger;
        }

        public async Task<(string Output, string Error)> Run(string executable, string argumentsTemplate, CancellationToken cancellationToken, params string[] paths)
        {
            var command = GetCommand(executable, argumentsTemplate, paths);
            await logger.LogInfoAsync($"Running command: '{command.Executable} {command.Arguments}'...", cancellationToken);
            using (var shell = new ShellCommand(command.Executable, command.Arguments))
            {
                await shell.Execute(cancellationToken);

                return (shell.Output, shell.Error);
            }
        }

        private (string Executable, string Arguments) GetCommand(string executable, string argumentsTemplate, string[] paths)
        {
            if (!platformChecker.IsWindows())
            {
                return (executable, string.Format(argumentsTemplate, paths));
            }
            else
            {
                var linuxPaths = paths.Select(TransformPathToLinux);
                return ("C:\\Program Files\\Git\\bin\\bash.exe", $"-c \"{executable} {string.Format(argumentsTemplate, linuxPaths.ToArray())}\"");
            }
        }

        public string TransformPathToLinux(string windowsPath)
        {
            if (!platformChecker.IsWindows())
            {
                return windowsPath;
            }

            var parts = windowsPath.Split(":");
            var partition = parts[0];
            var path = parts[1].Replace('\\', '/');
            var fullPath = $"/{partition}{path}";

            return fullPath;
        }
    }
}
