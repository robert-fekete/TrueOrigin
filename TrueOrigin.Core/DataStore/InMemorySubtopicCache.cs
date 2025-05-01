namespace TrueOrigin.Core.DataStore
{
    internal class InMemorySubtopicCache
    {
        private readonly Dictionary<(string, string), long> nameToId = new();
        private readonly Dictionary<long, (string, string)> idToName = new();
        private int id = 0;
        
        public long GetSubtopicId(string instance, string type)
        {
            var key = (instance, type);
            if (!nameToId.ContainsKey(key))
            {
                nameToId[key] = id;
                idToName[id] = key;
                id++;
            }

            return nameToId[key];
        }

        public (string Instance, string Type) GetNames(long id)
        {
            return idToName[id];
        }
    }
}
