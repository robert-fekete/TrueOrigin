using Common.Core.Extensions;
using Common.Core.Log;
using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrueOrigin.Core;
using TrueOrigin.Core.DataStore.FileStore;

namespace TrueOrigin.Tooling
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var serviceProvider = SetupEnvironment();
            var logger = serviceProvider.GetRequiredService<ILogger>();
            var cancellationToken = CancellationToken.None;
            await logger.LogInfoAsync("Starting the application", cancellationToken);

            await ValidateInitializables(serviceProvider.GetRequiredService<IEnumerable<IInitializable>>(), logger, cancellationToken);

            //var service = serviceProvider.GetRequiredService<AgentCreator>();
            var service = serviceProvider.GetRequiredService<ISegmentFileDebugViewFactory>();

            var paths = new[] 
            {
                @"D:\TrueOrigin\Store\bucket_1m\TestNS\Metrics_Client\20250503.bin",
                @"D:\TrueOrigin\Store\bucket_5m\TestNS\Metrics_Client\20250503.bin",
                @"D:\TrueOrigin\Store\bucket_1h\TestNS\Metrics_Client\20250503.bin",
                @"D:\TrueOrigin\Store\bucket_12h\TestNS\Metrics_Client\20250503.bin",
                @"D:\TrueOrigin\Store\bucket_1d\TestNS\Metrics_Client\20250503.bin",
            };
            foreach (var filePath in paths)
            {
                using (var file = service.GetSegmentFile(filePath))
                {
                    Console.WriteLine(filePath);
                    foreach(var agg in file.GetAllDataPoints())
                    {
                        Console.WriteLine($"  {agg}");
                    }
                }
            }
        }


        // Helper functions
        private static IServiceProvider SetupEnvironment()
        {
            var root = PathExtensions.ResolveRelativePath(".");
            var environmentName = Environment.GetEnvironmentVariable("NETCORE_ENVIRONMENT");
            //environmentName = null;
            environmentName = environmentName == null ? string.Empty : "." + environmentName;
            var builder = new ConfigurationBuilder()
                .SetBasePath(root)
                //.AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile($"appsettings{environmentName}.json", optional: true)
                .AddEnvironmentVariables();
            var configuration = builder.Build();

            var services = new ServiceCollection();
            RegisterServices(services, configuration);

            var serviceProvider = services.BuildServiceProvider();

            return serviceProvider;
        }

        private static async Task ValidateInitializables(IEnumerable<IInitializable> initializables, ILogger logger, CancellationToken token)
        {
            await logger.LogInfoAsync("Initializing objects", token);
            var count = 0;
            foreach (var initializable in initializables)
            {
                await initializable.InitAsync(token);
                count++;
            }
            await logger.LogInfoAsync($"Successfully initialized {count} initializables", token);
        }

        private static void RegisterServices(ServiceCollection services, IConfigurationRoot configuration)
        {
            services.RegisterLogger(configuration);
            services.RegisterSegmentFileInspectionTools(configuration.GetSection("MetricsServerConfig"));
        }
    }
}