using Common.Database;
using System.Data.Common;
using System.Data.SQLite;

namespace TrueOrigin.Core.DataStore.PathResolution.Database
{
    internal class PathSegmentSerializer : IDatabaseSerializer<PathSegmentEntry>
    {
        public IReadOnlyCollection<DbParameter> GetInsertParameters(PathSegmentEntry item)
        {
            return new[]
            {
                new SQLiteParameter("@NAMESPACE", item.Namespace),
                new SQLiteParameter("@TOPIC", item.Topic),
                new SQLiteParameter("@SEGMENT", item.Segment),
            };
        }

        public PathSegmentEntry GetItem(DbDataReader reader)
        {
            var id = reader.GetInt64(0);
            var ns = reader.GetString(1);
            var topic = reader.GetString(2);
            var segment = reader.GetString(3);

            return new PathSegmentEntry(id, ns, topic, segment);
        }
    }
}
