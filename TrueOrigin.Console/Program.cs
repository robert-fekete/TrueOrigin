using Common.Core.Extensions;
using Common.Core.Log;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrueOrigin.Client;
using TrueOrigin.Core;

namespace TrueOrigin.Console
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
            var service = serviceProvider.GetRequiredService<IMetricsService>();
            var client = serviceProvider.GetRequiredService<IMetricsClient>();

            var now = DateTime.UtcNow;
            client.Emit("Test", "Data", "default", "default", 1);
            client.Emit("Test", "Data", "default", "default", 3);
            client.Emit("Test", "Data", "default", "default", 6);
            client.Emit("Test", "Data", "default", "default", 7);

            //var data = new MetricDataBuffer();
            //data.Reset("Test", "Data", "default", "default", now, 1);
            //await service.Insert(data, cancellationToken);
            //data.Reset("Test", "Data", "default", "default", now.AddMinutes(1), 2);
            //await service.Insert(data, cancellationToken);
            //data.Reset("Test", "Data", "default", "default", now.AddMinutes(90), 4);
            //await service.Insert(data, cancellationToken);
            //data.Reset("Test", "Data", "default", "default", now.AddMinutes(91), 2);
            //await service.Insert(data, cancellationToken);

            Thread.Sleep(100);
            var result = await service.Query("Test", "Data", now.AddMinutes(-10), now.AddHours(2), BucketSize.Size1m, cancellationToken);
            System.Console.WriteLine("Minute results");
            foreach (var item in result.OrderBy(i => i.Timestamp))
            {
                System.Console.WriteLine(item);
            }
            var result2 = await service.Query("Test", "Data", now.AddMinutes(-20), now.AddHours(2), BucketSize.Size1h, cancellationToken);
            System.Console.WriteLine("Hour results");
            foreach (var item in result2.OrderBy(i => i.Timestamp))
            {
                System.Console.WriteLine(item);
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
            services.RegisterMetricPublishers(configuration);
            services.RegisterMetricsClient(configuration.GetSection("MetricsConfig"));
            //services.RegisterConfig<OfflineDataStoreConfiguration>(configuration.GetSection("OfflineDataStoreConfiguration"));
            //services.RegisterConfig<ExecutionEngineConfiguration>(configuration.GetSection("ExecutionEngineConfiguration"));

            //services.AddSingleton(sp =>
            //{
            //    var apiName = sp.GetRequiredService<CalibrationConfiguration>().ApiName;
            //    return sp.GetRequiredService<AlpacaApiFacadeFactory>().CreateDataApiFacade(apiName);
            //});
        }
    }
}