using Common.Database;
using System.Text;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database
{
    internal class QueryFactory
    {
        internal string CreateInsertMetricDefinitionQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            return CreateGenericInsertItemQuery(tableDefinition);
        }

        internal string CreateInsertTopicQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            return CreateGenericInsertItemQuery(tableDefinition);
        }

        internal string CreateQueryAllMetricDefinitionsQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            return CreateGenericQueryAllItemsQuery(tableDefinition);
        }

        internal string CreateQuerySingleMetricDefinitionQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            return CreateGenericQuerySingleItemQuery(tableDefinition);
        }

        internal string CreateQueryAllTopicsQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            return CreateGenericQueryAllItemsQuery(tableDefinition);
        }

        internal string CreateQuerySingleTopicQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            return CreateGenericQuerySingleItemQuery(tableDefinition);
        }

        private string CreateGenericInsertItemQuery(ITableDefinition<CatalogDb> tableDefinition)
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

        private string CreateGenericQueryAllItemsQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            var builder = new StringBuilder();

            AppendGenericQueryAllItemsQuery(builder, tableDefinition);

            return builder.ToString();
        }

        private void AppendGenericQueryAllItemsQuery(StringBuilder builder, ITableDefinition<CatalogDb> tableDefinition)
        {
            builder.Append($"SELECT ");
            builder.Append($"ID, ");
            builder.Append(string.Join(", ", tableDefinition.Columns.Select(c => c.Name)));
            builder.Append($" FROM {tableDefinition.TableName} ");
        }

        private string CreateGenericQuerySingleItemQuery(ITableDefinition<CatalogDb> tableDefinition)
        {
            var builder = new StringBuilder();

            AppendGenericQueryAllItemsQuery(builder, tableDefinition);
            builder.Append("WHERE ID = @ID");

            return builder.ToString();
        }
    }
}
