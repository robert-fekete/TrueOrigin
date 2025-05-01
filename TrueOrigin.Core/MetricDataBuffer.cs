namespace TrueOrigin.Core
{
    public class MetricDataBuffer
    {
        private const int TOTAL_SIZE = 6 * 8;

        public string Namespace { get; private set; }
        public string Topic { get; private set; }
        public string Instance { get; private set; }
        public string Type { get; private set; }
        public DateTime Timestamp { get; private set; }
        public long Value { get; private set; }

        public void Reset(string @namespace, string topic, string instance, string type, DateTime timestamp, long value)
        {
            Namespace = @namespace;
            Topic = topic;
            Instance = instance;
            Type = type;
            Timestamp = timestamp;
            Value = value;
        }

        public void Serialize(byte[] buffer)
        {
            //if (buffer.Length < TOTAL_SIZE)
            //{
            //    throw new ArgumentException($"Buffer size {buffer.Length} is too small. {TOTAL_SIZE} bytes are needed");
            //}

        }

        public void Deserialize(byte[] buffer)
        {

        }
    }
}