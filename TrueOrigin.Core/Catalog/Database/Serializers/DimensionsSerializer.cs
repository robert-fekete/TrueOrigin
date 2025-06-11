using System.Data.Common;
using System.Data.SQLite;

namespace TrueOrigin.Core.Catalog.Database.Serializers
{
    internal class DImensionsSerializer
    {

        public IReadOnlyCollection<DbParameter> GetInsertParameters(long topicId, string dimensions, bool isDisabled)
        {
            return new[]
            {
                new SQLiteParameter("@TOPIC_ID", topicId),
                new SQLiteParameter("@DIMENSIONS", dimensions),
                new SQLiteParameter("@DISABLED", isDisabled),
            };
        }

        public DimensionsEntry GetTopic(DbDataReader reader)
        {
            var id = reader.GetInt64(0);
            var topicId = reader.GetInt64(1);
            var dimensions = reader.GetString(2);
            var isDisabled = reader.GetBoolean(3);

            return new DimensionsEntry(id, topicId, dimensions, isDisabled);
        }
    }
}
