using Common.Database;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database.TableDefinitions
{
    internal class MetricDefinitionTableDefinition : ITableDefinition<CatalogDb>
    {
        public string TableName => "METRIC_DEFINITIONS";
        public IReadOnlyCollection<ColumnDefinition> Columns => new ColumnDefinition[]
        {
            new ColumnDefinition("TOPIC_ID", "INTEGER"),
            new ColumnDefinition("INSTANCE", "TEXT"),
            new ColumnDefinition("TYPE", "TEXT"),
        };

        public (string OnConflict, IReadOnlyCollection<string> Columns) UniqueConstraint => ("ROLLBACK", new[] { "TOPIC_ID", "INSTANCE", "TYPE" });
    }
}
