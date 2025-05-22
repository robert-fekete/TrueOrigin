using System.Buffers.Binary;
using System.Text;

namespace TrueOrigin.Core.Ingestion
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

        public void Reset(DateTime timestamp, long value)
        {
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
            var offset = 0;
            offset = WriteString(offset, span, Namespace);
            offset = WriteString(offset, span, Topic);
            offset = WriteString(offset, span, Instance);
            offset = WriteString(offset, span, Type);
            offset = WriteLong(offset, span, Timestamp.Ticks);
            offset = WriteLong(offset, span, Value);
            //Console.WriteLine(BitConverter.ToString(buffer[..estimatedSize].ToArray()));

            return offset;
        }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {
            // Size was already read by the caller code
            var offset = 0;
            //Console.WriteLine(BitConverter.ToString(buffer[..70].ToArray()));
            (Namespace, offset) = ReadString(offset, buffer);
            (Topic, offset) = ReadString(offset, buffer);
            (Instance, offset) = ReadString(offset, buffer);
            (Type, offset) = ReadString(offset, buffer);
            (var ticks, offset) = ReadLong(offset, buffer);
            Timestamp = new DateTime(ticks, DateTimeKind.Utc);
            (Value, offset) = ReadLong(offset, buffer);
        }

        private (string, int) ReadString(int offset, ReadOnlySpan<byte> span)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(span.Slice(offset));
            var value = Encoding.UTF8.GetString(span.Slice(offset + 4, length));

            return (value, offset + 4 + length);
        }

        private int WriteString(int offset, Span<byte> span, string value)
        {
            var count = Encoding.UTF8.GetBytes(value, span.Slice(offset + 4));
            BinaryPrimitives.WriteInt32BigEndian(span.Slice(offset), count);

            return offset + count + 4;
        }

        public (long, int) ReadLong(int offset, ReadOnlySpan<byte> span)
        {
            var value = BinaryPrimitives.ReadInt64BigEndian(span.Slice(offset));
            return (value, offset + 8);
        }

        private int WriteLong(int offset, Span<byte> span, long value)
        {
            BinaryPrimitives.WriteInt64BigEndian(span.Slice(offset), value);

            return offset + 8;
        }

        private int EstimateSize()
        {
            return Namespace.Length + Topic.Length + Instance.Length + Type.Length + 4 * 4 + 2 * 8;
        }

        public override string ToString()
        {
            return $"[{Timestamp}] {Namespace}/{Topic}/{Instance}/{Type}: {Value}";
        }
    }
}