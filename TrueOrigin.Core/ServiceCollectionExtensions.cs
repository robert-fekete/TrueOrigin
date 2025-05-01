using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrueOrigin.Core.DataStore;

namespace TrueOrigin.Core
{
    public static class ServiceCollectionExtensions
    {
        public static void RegisterMetricPublishers(this IServiceCollection services, IConfiguration config)
        {
            services.AddSingleton<BucketStartTimeConverter>();
            services.AddSingleton<IMetricsStore, InMemoryStore>();
            services.AddSingleton<IMetricsService, MetricsService>();
        }
    }
}
