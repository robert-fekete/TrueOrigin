using Common.Database;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.Catalog.Database;
using TrueOrigin.Core.Catalog.Database.Component;
using TrueOrigin.Core.Catalog.Database.Serializers;
using TrueOrigin.Core.Catalog.Database.TableDefinitions;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.DataStore;
using TrueOrigin.Core.DataStore.Cache;
using TrueOrigin.Core.DataStore.FileStore;
using TrueOrigin.Core.DataStore.FileStore.LifeCycle;
using TrueOrigin.Core.DataStore.FileStore.Validation;
using TrueOrigin.Core.MetricsClient;

namespace TrueOrigin.Core
{
    [ExcludeFromCodeCoverage]
    public static class ServiceCollectionExtensions
    {
        public static void RegisterMetricsServices(this IServiceCollection services, IConfigurationSection config)
        {
            services.RegisterConfig<MetricsStoreConfiguration>(config);
            services.RegisterCatalogDatabase(config);

            services.AddSingleton<ICatalogService, CatalogService>();

            services.AddSingleton<TopicCache>(new[] {typeof(IInitializable)});
            services.AddSingleton<MetricDefinitionCache>(new[] {typeof(IInitializable)});

            services.AddSingleton<BucketStartTimeConverter>();
            services.AddSingleton<SegmentFileValidator>();
            services.AddSingleton<ISegmentFileCache, SegmentFileCache>();
            services.AddSingleton<ISegmentFileFactory, SegmentFileFactory>();
            services.AddSingleton<ISegmentFileSealer, SegmentFileSealer>();
            services.AddSingleton<ISegmentFileAccessFactory, SegmentFileAccessFactory>();
            services.AddSingleton<ISegmentFileAccessCache, SegmentFileAccessCache>();
            services.AddSingleton<IMetricsStore, FileMetricsStore>();
            services.AddSingleton<IMetricsService, MetricsService>();

            services.AddSingleton<IMetricsClient, AggregatingMetricsClient>();
        }
        public static void RegisterCatalogDatabase(this IServiceCollection services, IConfigurationSection config)
        {
            services.RegisterDatabaseConfig<CatalogDb>(config.GetSection("Database"));

            services.AddSingleton<QueryFactory>();
            services.AddSingleton<TopicDatabaseComponent>();
            services.AddSingleton<MetricDefinitionDatabaseComponent>();
            services.AddSingleton<TopicSerializer>();
            services.AddSingleton<MetricDefinitionSerializer>();
            services.AddSingleton<TopicTableDefinition>(new[] { typeof(ITableDefinition<CatalogDb>) });
            services.AddSingleton<MetricDefinitionTableDefinition>(new[] { typeof(ITableDefinition<CatalogDb>) });
        }
    }
}
