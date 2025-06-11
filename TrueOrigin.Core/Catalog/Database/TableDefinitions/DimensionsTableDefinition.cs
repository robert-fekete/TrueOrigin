using Common.Database;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database.TableDefinitions
{
    internal class DimensionsTableDefinition : ITableDefinition<MetricsDb>
    {
        public string TableName => "DIMENSIONS";
        public IReadOnlyCollection<ColumnDefinition> Columns => new ColumnDefinition[]
        {
            new ColumnDefinition("TOPIC_ID", "INTEGER"),
            new ColumnDefinition("DIMENSIONS", "TEXT"),
            new ColumnDefinition("DISABLED", "INTEGER"),
        };

        public (string OnConflict, IReadOnlyCollection<string> Columns) UniqueConstraint => ("ROLLBACK", new[] { "TOPIC_ID", "DIMENSIONS"});
    }
}
