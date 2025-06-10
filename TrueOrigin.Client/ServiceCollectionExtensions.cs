using Common.Core.Log;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using TrueOrigin.Client.Configuration;
using TrueOrigin.Client.Publishing;

namespace TrueOrigin.Client
{
    public static class ServiceCollectionExtensions
    {
        public static void RegisterMetricsClient(this IServiceCollection services, IConfigurationSection config)
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.RegisterLogger(config);

            serviceCollection.RegisterConfig<MetricsConfig>(config);
            serviceCollection.AddSingleton<FilePublisher>();
            serviceCollection.AddSingleton<MetricsBuilderObjectPool>();
            serviceCollection.AddSingleton<MetricsBackgroundService>();

            var serviceProvider = serviceCollection.BuildServiceProvider();
            services.AddSingleton<IInitializable, IDisposable, MetricsBackgroundService>(serviceProvider.GetRequiredService<MetricsBackgroundService>());
            services.AddTransient<IMetricsClient>(sp => sp.GetRequiredService<MetricsBackgroundService>().CreateClient());
        }
    }
}
