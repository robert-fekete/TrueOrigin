namespace TrueOrigin.Core
{
    public class MetricDataBuffer
    {
        public const int TOTAL_SIZE = 6 * 8;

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

        public int Serialize(byte[] buffer)
        {
            //if (buffer.Length < TOTAL_SIZE)
            //{
            //    throw new ArgumentException($"Buffer size {buffer.Length} is too small. {TOTAL_SIZE} bytes are needed");
            //}

            buffer[0] = 65;
            return 2;
        }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {

        }
    }
}