using Common.Database;
using System.Text;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database
{
    internal class QueryFactory
    {
        internal string CreateInsertDimensionsQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericInsertItemQuery(tableDefinition);
        }

        internal string CreateInsertTopicQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericInsertItemQuery(tableDefinition);
        }

        internal string CreateQueryAllDimensionsQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericQueryAllItemsQuery(tableDefinition);
        }

        internal string CreateQuerySingleDimensionsQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericQuerySingleItemQuery(tableDefinition);
        }

        internal string CreateQueryAllTopicsQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericQueryAllItemsQuery(tableDefinition);
        }

        internal string CreateQuerySingleTopicQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericQuerySingleItemQuery(tableDefinition);
        }

        internal string CreateUpdateTopicDisabledQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericUpdateDisabledQuery(tableDefinition);
        }

        internal string CreateUpdateDimensionsDisabledQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            return CreateGenericUpdateDisabledQuery(tableDefinition);
        }

        private string CreateGenericInsertItemQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            var builder = new StringBuilder();

            builder.Append($"INSERT INTO {tableDefinition.TableName} (");
            builder.Append(string.Join(", ", tableDefinition.Columns.Select(c => c.Name)));
            builder.Append(") VALUES (");
            builder.Append(string.Join(", ", tableDefinition.Columns.Select(c => $"@{c.Name}")));
            builder.Append(");");

            AppendGenericQueryAllItemsQuery(builder, tableDefinition);

            builder.Append($" WHERE ID = last_insert_rowid();");

            return builder.ToString();
        }

        private string CreateGenericQueryAllItemsQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            var builder = new StringBuilder();

            AppendGenericQueryAllItemsQuery(builder, tableDefinition);

            return builder.ToString();
        }

        private void AppendGenericQueryAllItemsQuery(StringBuilder builder, ITableDefinition<MetricsDb> tableDefinition)
        {
            builder.Append($"SELECT ");
            builder.Append($"ID, ");
            builder.Append(string.Join(", ", tableDefinition.Columns.Select(c => c.Name)));
            builder.Append($" FROM {tableDefinition.TableName} ");
        }

        private string CreateGenericQuerySingleItemQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            var builder = new StringBuilder();

            AppendGenericQueryAllItemsQuery(builder, tableDefinition);
            builder.Append("WHERE ID = @ID");

            return builder.ToString();
        }

        internal string CreateGenericUpdateDisabledQuery(ITableDefinition<MetricsDb> tableDefinition)
        {
            var builder = new StringBuilder();

            builder.Append($"UPDATE {tableDefinition.TableName} ");
            builder.Append("SET DISABLED = @DISABLED ");
            builder.Append("WHERE ID = @ID");

            return builder.ToString();
        }
    }
}
