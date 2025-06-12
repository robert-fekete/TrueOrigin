using Common.Primitives.Log;
using Microsoft.Extensions.Hosting;

namespace TrueOrigin.MetricsCollector
{
    public abstract class HostedService : IHostedService, IDisposable
    {
        private static readonly TimeSpan DEFAULT_DISPOSE_TIMEOUT = TimeSpan.FromSeconds(10);

        private readonly Thread worker;
        private readonly string name;
        private readonly TimeSpan disposeTimeout;
        private readonly ILogger logger;

        private CancellationTokenSource cts = new();
        protected volatile bool isDisposed;
        public HostedService(string name, ILogger logger)
            : this(name, DEFAULT_DISPOSE_TIMEOUT, logger)
        { }

        public HostedService(string name, TimeSpan disposeTimeout, ILogger logger)
        {
            worker = new Thread(Run)
            {
                IsBackground = true,
                Name = $"{name} background service",
            };
            this.name = name;
            this.disposeTimeout = disposeTimeout;
            this.logger = logger;
        }

        private void Run()
        {
            try
            {
                RunAsync(cts.Token).GetAwaiter().GetResult();
                logger.LogInfo($"Background thread '{name}' finished cleanly");
            }
            catch (OperationCanceledException)
            {
                // Clean shutdown
            }
            catch (Exception ex)
            {
                // Direct exception, no unwrapping needed
                logger.LogError($"Background thread '{name}' failed", ex);
            }
        }

        public virtual async Task StartAsync(CancellationToken cancellationToken)
        {
            await logger.LogInfoAsync($"Starting '{name}' background service...", cancellationToken);
            await InitAsync(cancellationToken);
            worker.Start();
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            await logger.LogInfoAsync($"Stopping '{name}' background service...", cancellationToken);
            Dispose();
        }

        protected abstract Task RunAsync(CancellationToken cancellationToken);
        protected abstract Task InitAsync(CancellationToken cancellationToken);

        protected virtual void Dispose(bool disposing)
        { }

        public void Dispose()
        {
            if (isDisposed) return;

            cts?.Cancel();
            worker.Join(disposeTimeout);

            cts?.Dispose();
            var oldCts = Interlocked.Exchange(ref cts, null);
            if (oldCts is null)
            {
                return;
            }

            Dispose(true);

            isDisposed = true;
            GC.SuppressFinalize(this);
        }

        ~HostedService()
        {
            Dispose(false);
        }
    }
}
