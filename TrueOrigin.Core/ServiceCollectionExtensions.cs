using Common.Database;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.Catalog.Database;
using TrueOrigin.Core.Catalog.Database.Component;
using TrueOrigin.Core.Catalog.Database.Serializers;
using TrueOrigin.Core.Catalog.Database.TableDefinitions;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.FileStore;

namespace TrueOrigin.Core
{
    public static class ServiceCollectionExtensions
    {
        public static void RegisterMetricsServices(this IServiceCollection services, IConfigurationSection config)
        {
            services.RegisterConfig<MetricsStoreConfiguration>(config);
            services.RegisterDatabaseConfig<CatalogDb>(config.GetSection("Database"));

            services.AddSingleton<CatalogService>();
            services.AddSingleton<QueryFactory>();
            services.AddSingleton<TopicDatabaseComponent>();
            services.AddSingleton<MetricDefinitionDatabaseComponent>();
            services.AddSingleton<TopicSerializer>();
            services.AddSingleton<MetricDefinitionSerializer>();
            services.AddSingleton<TopicTableDefinition>(new[] { typeof(ITableDefinition<CatalogDb>) });
            services.AddSingleton<MetricDefinitionTableDefinition>(new[] { typeof(ITableDefinition<CatalogDb>) });

            services.AddSingleton<TopicCache>(new[] {typeof(IInitializable)});
            services.AddSingleton<MetricDefinitionCache>(new[] { typeof(IInitializable) });

            services.AddSingleton<BucketStartTimeConverter>();
            services.AddSingleton<SegmentFileFactory>();
            services.AddSingleton<SegmentFileAccessCache>();
            services.AddSingleton<IMetricsStore, FileMetricsStore>();
            services.AddSingleton<IMetricsService, MetricsService>();
        }

        public static void RegisterSegmentFileInspectionTools(this IServiceCollection services, IConfigurationSection config)
        {
            services.RegisterConfig<MetricsStoreConfiguration>(config);

            services.AddSingleton<BucketStartTimeConverter>();
            services.AddSingleton<ISegmentFileDebugViewFactory, SegmentFileFactory>();
        }
    }
}
