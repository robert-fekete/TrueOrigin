using Common.Database;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.Catalog.Database.TableDefinitions
{
    internal class TopicTableDefinition : ITableDefinition<MetricsDb>
    {
        public string TableName => "TOPICS";
        public IReadOnlyCollection<ColumnDefinition> Columns => new ColumnDefinition[]
        {
            new ColumnDefinition("NAMESPACE", "TEXT"),
            new ColumnDefinition("TOPIC", "TEXT"),
            new ColumnDefinition("DISABLED", "INTEGER"),
        };

        public (string OnConflict, IReadOnlyCollection<string> Columns) UniqueConstraint => ("ROLLBACK", new[] { "NAMESPACE", "TOPIC" });
    }
}
