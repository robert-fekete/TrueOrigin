using Common.Database.Executors;
using Common.Primitives.Exceptions;
using Common.Primitives.Log;
using System.Data.SQLite;
using TrueOrigin.Core.Catalog.Database.Serializers;
using TrueOrigin.Core.Catalog.Database.TableDefinitions;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database.Component
{
    internal class MetricDefinitionDatabaseComponent
    {
        private readonly IDatabaseExecutor<CatalogDb> databaseExecutor;
        private readonly QueryFactory queryFactory;
        private readonly MetricDefinitionSerializer serializer;
        private readonly MetricDefinitionTableDefinition tableDefinition;
        private readonly ILogger logger;

        public MetricDefinitionDatabaseComponent(IDatabaseExecutor<CatalogDb> databaseExecutor,
                                                 QueryFactory queryFactory,
                                                 MetricDefinitionSerializer serializer,
                                                 MetricDefinitionTableDefinition tableDefinition,
                                                 ILogger logger)
        {
            this.databaseExecutor = databaseExecutor;
            this.queryFactory = queryFactory;
            this.serializer = serializer;
            this.tableDefinition = tableDefinition;
            this.logger = logger;
        }

        internal async Task<MetricDefinitionEntry> CreateMetricDefinition(long topicId, string instance, string type, CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateInsertMetricDefinitionQuery(tableDefinition);
                var parameters = serializer.GetInsertParameters(topicId, instance, type);
                var createdEntries = await op.ExecuteReaderAsync(query, parameters, serializer.GetTopic, cancellationToken);

                if (createdEntries.Count == 0)
                {
                    throw new DatabaseException($"Metric definition {(topicId, instance, type)} couldn't be created in the DB");
                }
                if (createdEntries.Count > 1)
                {
                    await logger.LogWarningAsync($"Multiple DB metric definition entries were created for ({(topicId, instance, type)})", cancellationToken);
                }

                return createdEntries.First();
            }, cancellationToken);
        }

        internal async Task<IEnumerable<MetricDefinitionEntry>> GetAllMetricDefinitions(CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateQueryAllMetricDefinitionsQuery(tableDefinition);
                var entries = await op.ExecuteReaderAsync(query, serializer.GetTopic, cancellationToken);

                return entries;
            }, cancellationToken);
        }

        internal async Task<IEnumerable<MetricDefinitionEntry>> GetMetricDefinition(long id, CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateQuerySingleMetricDefinitionQuery(tableDefinition);
                var parameters = new[]
                {
                    new SQLiteParameter("@ID", id),
                };
                var entries = await op.ExecuteReaderAsync(query, parameters, serializer.GetTopic, cancellationToken);

                return entries;
            }, cancellationToken);
        }
    }
}
