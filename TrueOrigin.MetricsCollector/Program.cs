using Common.Core.Extensions;
using Common.Core.Log;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Factory;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var serviceProvider = SetupEnvironment();
            var logger = serviceProvider.GetRequiredService<ILogger>();
            var cancellationToken = CancellationToken.None;
            await logger.LogInfoAsync("Starting the application", cancellationToken);

            await ExecuteInitializables(serviceProvider.GetRequiredService<IEnumerable<IInitializable>>(), logger, cancellationToken);

            await Run(serviceProvider, cancellationToken);

            await logger.LogInfoAsync("Cleaning up the application", cancellationToken);
            await ExecuteDisposables(serviceProvider.GetRequiredService<IEnumerable<IDisposable>>(), logger, cancellationToken);
        }

        private static async Task Run(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var metricsCollector = serviceProvider.GetRequiredService<MetricsCollector>();
            await metricsCollector.Run(cancellationToken);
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

        private static async Task ExecuteInitializables(IEnumerable<IInitializable> initializables, ILogger logger, CancellationToken token)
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

        private static async Task ExecuteDisposables(IEnumerable<IDisposable> disposables, ILogger logger, CancellationToken token)
        {
            await logger.LogInfoAsync("Disposing objects", token);
            var count = 0;
            foreach (var disposable in disposables)
            {
                disposable.Dispose();
                count++;
            }
            await logger.LogInfoAsync($"Successfully disposed of {count} objects", token);
        }

        private static void RegisterServices(ServiceCollection services, IConfigurationRoot configuration)
        {
            services.RegisterLogger(configuration);
            services.RegisterConfig<MetricsConfiguration>(configuration.GetSection("MetricsConfiguration"));

            services.AddSingleton<IShellCommand, LinuxShellCommand>();
            services.AddSingleton<PlatformChecker>();
            services.AddSingleton<CollectorFactory>();
            services.AddSingleton<MetricsCollector>();

            // Register dependencies
            // Database: services.RegisterDatabaseConfig<[DB_TYPE]>(config.GetSection("Database"));
            // Example: services.RegisterDatabaseConfig<MetricsDb>(config.GetSection("Database"));

            // Database table: services.RegisterDatabaseComponent<[DB_TYPE], [ENTITY], [SERIALIZER], [TABLE_DEFINITION]>()
            // Example: services.RegisterDatabaseComponent<MetricsDb, PathSegmentEntry, PathSegmentSerializer, PathSegmentTableDefinition>()

            // Custom database table: services.AddSingleton<[DATABASE_COMPONENT]>();
            // Example: services.AddSingleton<TopicDatabaseComponent>();
        }
    }
}