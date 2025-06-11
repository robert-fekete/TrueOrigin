using Common.Database.Executors;
using Common.Primitives.Exceptions;
using Common.Primitives.Log;
using System.Data.SQLite;
using TrueOrigin.Core.Catalog.Database.Serializers;
using TrueOrigin.Core.Catalog.Database.TableDefinitions;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database.Component
{
    internal class TopicDatabaseComponent
    {
        private readonly IDatabaseExecutor<MetricsDb> databaseExecutor;
        private readonly QueryFactory queryFactory;
        private readonly TopicSerializer serializer;
        private readonly TopicTableDefinition tableDefinition;
        private readonly ILogger logger;

        public TopicDatabaseComponent(IDatabaseExecutor<MetricsDb> databaseExecutor,
                                      QueryFactory queryFactory,
                                      TopicSerializer serializer,
                                      TopicTableDefinition tableDefinition,
                                      ILogger logger)
        {
            this.databaseExecutor = databaseExecutor;
            this.queryFactory = queryFactory;
            this.serializer = serializer;
            this.tableDefinition = tableDefinition;
            this.logger = logger;
        }

        internal async Task<TopicEntry> CreateTopic(string @namespace, string topic, CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateInsertTopicQuery(tableDefinition);
                var parameters = serializer.GetInsertParameters(@namespace, topic, false);
                var createdEntries = await op.ExecuteReaderAsync(query, parameters, serializer.GetTopic, cancellationToken);

                if (createdEntries.Count == 0)
                {
                    throw new DatabaseException($"Topic {(@namespace, topic)} couldn't be created in the DB");
                }
                if (createdEntries.Count > 1)
                {
                    await logger.LogWarningAsync($"Multiple DB topic entries were created for ({(@namespace, topic)})", cancellationToken);
                }

                return createdEntries.First();
            }, cancellationToken);
        }

        internal async Task<IEnumerable<TopicEntry>> GetAllTopics(CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateQueryAllTopicsQuery(tableDefinition);
                var entries = await op.ExecuteReaderAsync(query, serializer.GetTopic, cancellationToken);

                return entries;
            }, cancellationToken);
        }

        internal async Task<IEnumerable<TopicEntry>> GetTopic(long id, CancellationToken cancellationToken)
        {
            return await databaseExecutor.RunWithTransaction(async op =>
            {
                var query = queryFactory.CreateQuerySingleTopicQuery(tableDefinition);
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
                var query = queryFactory.CreateUpdateTopicDisabledQuery(tableDefinition);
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
