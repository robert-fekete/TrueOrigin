using System.Data.Common;
using System.Data.SQLite;

namespace TrueOrigin.Core.Catalog.Database.Serializers
{
    internal class MetricDefinitionSerializer
    {

        public IReadOnlyCollection<DbParameter> GetInsertParameters(long topicId, string instance, string type)
        {
            return new[]
            {
                new SQLiteParameter("@TOPIC_ID", topicId),
                new SQLiteParameter("@INSTANCE", instance),
                new SQLiteParameter("@TYPE", type),
            };
        }

        public MetricDefinitionEntry GetTopic(DbDataReader reader)
        {
            var id = reader.GetInt64(0);
            var topicId = reader.GetInt64(1);
            var instance = reader.GetString(2);
            var type = reader.GetString(3);

            return new MetricDefinitionEntry(id, topicId, instance, type);
        }
    }
}
