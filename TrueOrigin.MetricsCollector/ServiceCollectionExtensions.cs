using Common.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;
using TrueOrigin.MetricsCollector.Configuration;
using TrueOrigin.MetricsCollector.Factory;
using TrueOrigin.MetricsCollector.Scheduling;
using TrueOrigin.MetricsCollector.Utils;

namespace TrueOrigin.MetricsCollector
{
    [ExcludeFromCodeCoverage]
    public static class ServiceCollectionExtensions
    {
        public static void RegisterMetricCollectors(this IServiceCollection services, IConfigurationSection config)
        {
            services.RegisterConfig<MetricsConfiguration>(config);
            services.AddSingleton<SchedulingServiceConfiguration>(sp => sp.GetRequiredService<MetricsConfiguration>().SchedulingService);

            services.AddSingleton<PlatformChecker>();
            services.AddSingleton<IShellCommand, LinuxShellCommand>();
            services.AddSingleton<CollectorFactory>();
            services.AddSingleton<ScheduleFactory>();

            services.AddHostedService<SchedulerBackgroundService>();
        }
    }
}
