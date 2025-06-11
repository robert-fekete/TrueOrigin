using Common.Database;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.Catalog.Cache;
using TrueOrigin.Core.Catalog.Database.Component;
using TrueOrigin.Core.Catalog.Database.Serializers;
using TrueOrigin.Core.Catalog.Database.TableDefinitions;
using TrueOrigin.Core.Configuration;
using TrueOrigin.Core.Database;
using TrueOrigin.Core.DataStore;
using TrueOrigin.Core.DataStore.LifeCycle;
using TrueOrigin.Core.DataStore.ObjectPool;
using TrueOrigin.Core.DataStore.PathResolution;
using TrueOrigin.Core.DataStore.PathResolution.Database;
using TrueOrigin.Core.DataStore.Serialization;
using TrueOrigin.Core.Ingestion;
using TrueOrigin.Core.InternalMetrics;
using TrueOrigin.Core.ObjectPool;
using TrueOrigin.Core.Query;

namespace TrueOrigin.Core
{
    [ExcludeFromCodeCoverage]
    public static class ServiceCollectionExtensions
    {
        public static void RegisterMetricsServices(this IServiceCollection services, IConfigurationSection config)
        {
            services.RegisterConfig<MetricsStoreConfiguration>(config);
            services.RegisterMetricsDatabase(config);

            services.AddSingleton<ICatalogService, CatalogService>();

            services.AddSingleton<TopicCache>(new[] {typeof(IInitializable)});
            services.AddSingleton<DimensionsCache>(new[] {typeof(IInitializable)});

            services.AddSingleton<BucketStartTimeConverter>();
            services.AddSingleton<IPathSegmentService, PathSegmentService>();
            services.AddSingleton<PathSegmentCache>(new[] { typeof(IInitializable) });
            services.AddSingleton<SegmentFilePathResolver>();
            services.AddSingleton<MetricBufferPooledPolicy>();
            services.AddSingleton<IObjectPool<MetricBucketBuffer>>(sp => 
                    new ObjectPoolWrapper<MetricBucketBuffer>(sp.GetRequiredService<MetricBufferPooledPolicy>()));
            services.AddSingleton<ISegmentFileCache, SegmentFileCache>();
            services.AddSingleton<ISegmentFileFactory, SegmentFileFactory>();
            services.AddSingleton<ISegmentFileSealer, SegmentFileSealer>();
            services.AddSingleton<ISegmentFileAccessFactory, SegmentFileAccessFactory>();
            services.AddSingleton<ISegmentFileAccessCache, SegmentFileAccessCache>();
            services.AddSingleton<IMetricsStore, FileMetricsStore>();
            services.AddSingleton<IMetricsService, MetricsService>();
            services.AddSingleton<IMetricTopicsService, MetricTopicsService>();

            services.AddSingleton<FileProcessor>();
            services.AddSingleton<MetricDataDeserializer>();

            services.AddSingleton<MetricsProcessor>();
            services.AddSingleton<MetricsQueue>();
            services.AddSingleton<IMetricsClient>(sp => sp.GetRequiredService<MetricsQueue>().CreateClient());
        }

        public static void RegisterMetricsDatabase(this IServiceCollection services, IConfigurationSection config)
        {
            services.RegisterDatabaseConfig<MetricsDb>(config.GetSection("Database"));

            services.AddSingleton<Catalog.Database.QueryFactory>();
            services.AddSingleton<TopicDatabaseComponent>();
            services.AddSingleton<DimensionsComponent>();
            services.AddSingleton<TopicSerializer>();
            services.AddSingleton<DImensionsSerializer>();
            services.AddSingleton<TopicTableDefinition>(new[] { typeof(ITableDefinition<MetricsDb>) });
            services.AddSingleton<DimensionsTableDefinition>(new[] { typeof(ITableDefinition<MetricsDb>) });

            services.RegisterDatabaseComponent<MetricsDb, PathSegmentEntry, PathSegmentSerializer, PathSegmentTableDefinition>();
        }

        public static void RegisterMetricsProcessingServices(this IServiceCollection services)
        {
            services.AddHostedService<IngestionMetricsProcessingService>();
            services.AddHostedService<InternalMetricsProcessingService>();
        }
    }
}
