using Common.Core.Extensions;
using Common.Core.Log;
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

            await ExecuteInitializables(serviceProvider.GetRequiredService<IEnumerable<IInitializable>>(), logger, cancellationToken);

            await Run(serviceProvider, cancellationToken);

            await logger.LogInfoAsync("Cleaning up the application", cancellationToken);
            await ExecuteDisposables(serviceProvider.GetRequiredService<IEnumerable<IDisposable>>(), logger, cancellationToken);
        }

        private static async Task Run(IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            //var service = serviceProvider.GetRequiredService<AgentCreator>();
            var service = serviceProvider.GetRequiredService<IMetricsService>();
            var client1 = serviceProvider.GetRequiredService<IMetricsClient>();
            var client2 = serviceProvider.GetRequiredService<IMetricsClient>();

            var emitter1 = new Emitter(client1, "Test emitter 1");
            //var emitter2 = new Emitter(client2, "Test emitter 2");

            emitter1.Start();
            //emitter2.Start();

            Thread.Sleep(500);

            //for (int i = 0; i < 10; i++)
            //{
            //    Thread.Sleep(60 * 1000);
            //}

            emitter1.Stop();
            Thread.Sleep(1000);
            //emitter2.Stop();
            //Thread.Sleep(60 * 1000);

            var now = DateTime.UtcNow;
            //var data = new MetricDataBuffer();
            //data.Reset("TestNS", "Metrics Client", "Queue Size", "default", now, 1);
            //await service.Insert(data, CancellationToken.None);
            //data.Reset("TestNS", "Test Topic", "Test Instance", "Test Type", now, 3);
            //await service.Insert(data, CancellationToken.None);
            //data.Reset("True Origin", "Processing speed", "A", "B", now, 6);
            //await service.Insert(data, CancellationToken.None);
            //data.Reset("StockGPT", "Agent Buy/Sell", "TSLA_TREND", "Buy", now, 8);
            //await service.Insert(data, CancellationToken.None);

            //var result = await service.Query("TestNS", "Test metrics", now.AddHours(-3), now.AddHours(1), BucketSize.Size1m, cancellationToken);
            //System.Console.WriteLine("Minute results");
            //foreach (var item in result)
            //{
            //    System.Console.WriteLine($"  {item}");
            //}
            //var result2 = await service.Query("TestNS", "Test metrics", now.AddHours(-3), now.AddHours(2), BucketSize.Size1h, cancellationToken);
            //System.Console.WriteLine("Hour results");
            //foreach (var item in result2)
            //{
            //    System.Console.WriteLine($"  {item}");
            //}

            // 18:06
            //var result3 = await service.Query("TestNS", "True Origin", now.AddMinutes(-15), now.AddHours(2), BucketSize.Size1m, cancellationToken);
            //System.Console.WriteLine("True Origin metrics");
            //foreach (var item in result3)
            //{
            //    System.Console.WriteLine($"  {item}");
            //}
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
            services.RegisterMetricsServices(configuration.GetSection("MetricsServerConfig"));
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