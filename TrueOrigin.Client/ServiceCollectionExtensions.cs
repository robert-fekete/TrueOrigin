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
            services.RegisterConfig<MetricsConfig>(config);
            services.AddSingleton<FilePublisher>();
            services.AddSingleton<MetricsBuilderObjectPool>();
            services.AddSingleton<IInitializable, IDisposable, MetricsBackgroundService>();
            services.AddTransient<IMetricsClient>(sp => sp.GetRequiredService<MetricsBackgroundService>().CreateClient());
        }
    }
}
