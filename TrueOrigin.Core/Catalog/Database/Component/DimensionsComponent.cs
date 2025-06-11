using Common.Database.Executors;
using Common.Primitives.Exceptions;
using Common.Primitives.Log;
using System.Data.SQLite;
using TrueOrigin.Core.Catalog.Database.Serializers;
using TrueOrigin.Core.Catalog.Database.TableDefinitions;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database.Component
{
    internal class DimensionsComponent
    {
        private readonly IDatabaseExecutor<MetricsDb> databaseExecutor;
        private readonly QueryFactory queryFactory;
        private readonly DImensionsSerializer serializer;
        private readonly DimensionsTableDefinition tableDefinition;
        private readonly ILogger logger;

        public DimensionsComponent(IDatabaseExecutor<MetricsDb> databaseExecutor,
                                   QueryFactory queryFactory,
                                   DImensionsSerializer serializer,
                                   DimensionsTableDefinition tableDefinition,
                                   ILogger logger)
        {
            this.databaseExecutor = databaseExecutor;
            this.queryFactory = queryFactory;
            this.serializer = serializer;
            this.tableDefinition = tableDefinition;
            this.logger = logger;
        }

        internal async Task<DimensionsEntry> CreateDimensions(long topicId, string dimensions, CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateInsertDimensionsQuery(tableDefinition);
                var parameters = serializer.GetInsertParameters(topicId, dimensions, false);
                var createdEntries = await op.ExecuteReaderAsync(query, parameters, serializer.GetTopic, cancellationToken);

                if (createdEntries.Count == 0)
                {
                    throw new DatabaseException($"Metric dimensions {(topicId, dimensions)} couldn't be created in the DB");
                }
                if (createdEntries.Count > 1)
                {
                    await logger.LogWarningAsync($"Multiple DB metric dimensions entries were created for ({(topicId, dimensions)})", cancellationToken);
                }

                return createdEntries.First();
            }, cancellationToken);
        }

        internal async Task<IEnumerable<DimensionsEntry>> GetAllDimensions(CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateQueryAllDimensionsQuery(tableDefinition);
                var entries = await op.ExecuteReaderAsync(query, serializer.GetTopic, cancellationToken);

                return entries;
            }, cancellationToken);
        }

        internal async Task<IEnumerable<DimensionsEntry>> GetDimensions(long id, CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateQuerySingleDimensionsQuery(tableDefinition);
                var parameters = new[]
                {
                    new SQLiteParameter("@ID", id),
                };
                var entries = await op.ExecuteReaderAsync(query, parameters, serializer.GetTopic, cancellationToken);

                return entries;
            }, cancellationToken);
        }

        internal async Task UpdateDisabled(long id, bool isDisabled, CancellationToken cancellationToken)
        {
            await databaseExecutor.Run(async op =>
            {
                var query = queryFactory.CreateUpdateDimensionsDisabledQuery(tableDefinition);
                var parameters = new[]
                {
                    new SQLiteParameter("@ID", id),
                    new SQLiteParameter("@DISABLED", isDisabled ? 1: 0),
                };

                await op.ExecuteNonQueryAsync(query, parameters, cancellationToken);
            }, cancellationToken);
        }
    }
}
