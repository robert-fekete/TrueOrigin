using Common.Database;
using TrueOrigin.Core.Database;

namespace TrueOrigin.Core.DataStore.PathResolution.Database
{
    internal class PathSegmentTableDefinition : ITableDefinition<MetricsDb, PathSegmentEntry>
    {
        public IReadOnlyCollection<ColumnDefinition> Columns => new ColumnDefinition[]
        {
            new ColumnDefinition("NAMESPACE", "TEXT"),
            new ColumnDefinition("TOPIC", "TEXT"),
            new ColumnDefinition("SEGMENT", "TEXT"),
        };

        bool ITableDefinition<MetricsDb>.IsAutoIncrement => true;

        public (string OnConflict, IReadOnlyCollection<string> Columns) UniqueConstraint => ("IGNORE", new[] { "NAMESPACE", "TOPIC" });
    }
}
