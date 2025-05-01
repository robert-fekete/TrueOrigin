using System.Buffers.Binary;
using System.Text;

namespace TrueOrigin.Core
{
    public class MetricDataBuffer
    {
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
            var estimatedSize = EstimateSize();
            if (buffer.Length < estimatedSize)
            {
                throw new ArgumentException($"Buffer size {buffer.Length} is too small. {estimatedSize} bytes are needed");
            }
            Span<byte> span = buffer;
            var offset = 4;
            offset = WriteString(offset, span, Namespace);
            offset = WriteString(offset, span, Topic);
            offset = WriteString(offset, span, Instance);
            offset = WriteString(offset, span, Type);
            offset = WriteLong(offset, span, Timestamp.Ticks);
            offset = WriteLong(offset, span, Value);
            WriteInt(0, span, offset); // Writing the size in the front
            Console.WriteLine(BitConverter.ToString(buffer[..estimatedSize].ToArray()));

            return offset + 4;
        }

        private int WriteString(int offset, Span<byte> span, string value)
        {
            var count = Encoding.UTF8.GetBytes(value, span.Slice(offset + 4));
            BinaryPrimitives.WriteInt32BigEndian(span.Slice(offset), count);

            return offset + count + 4;
        }

        private int WriteLong(int offset, Span<byte> span, long value)
        {
            BinaryPrimitives.WriteInt64BigEndian(span.Slice(offset), value);

            return offset + 8;
        }

        private int WriteInt(int offset, Span<byte> span, int value)
        {
            BinaryPrimitives.WriteInt32BigEndian(span.Slice(offset), value);

            return offset + 4;
        }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {

        }

        private int EstimateSize()
        {
            return 4 + Namespace.Length + Topic.Length + Instance.Length + Type.Length + 4 * 4 + 2 * 8;
        }
    }
}