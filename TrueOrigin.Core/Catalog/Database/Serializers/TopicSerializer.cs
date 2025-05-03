using System.Data.Common;
using System.Data.SQLite;

namespace TrueOrigin.Core.Catalog.Database.Serializers
{
    internal class TopicSerializer
    {

        public IReadOnlyCollection<DbParameter> GetInsertParameters(string @namespace, string topic)
        {
            return new[]
            {
                new SQLiteParameter("@NAMESPACE", @namespace),
                new SQLiteParameter("@TOPIC", topic),
            };
        }

        public TopicEntry GetTopic(DbDataReader reader)
        {
            var id = reader.GetInt64(0);
            var @namespace = reader.GetString(1);
            var topic = reader.GetString(2);

            return new TopicEntry(id, @namespace, topic);
        }
    }
}
