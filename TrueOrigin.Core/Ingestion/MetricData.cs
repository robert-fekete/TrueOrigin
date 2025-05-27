using System.Buffers.Binary;
using System.Text;

namespace TrueOrigin.Core.Ingestion
{
    public class MetricData : IMetricData
    {
        public string Namespace { get; set; }
        public string Topic { get; set; }
        public string Dimensions { get; set; }
        public DateTime Timestamp { get; set; }
        public long Value { get; set; }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {
            // Size was already read by the caller code
            var offset = 0;
            //Console.WriteLine(BitConverter.ToString(buffer[..70].ToArray()));
            (Namespace, offset) = ReadString(offset, buffer);
            (Topic, offset) = ReadString(offset, buffer);
            (Dimensions, offset) = ReadString(offset, buffer);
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

        public (long, int) ReadLong(int offset, ReadOnlySpan<byte> span)
        {
            var value = BinaryPrimitives.ReadInt64BigEndian(span.Slice(offset));
            return (value, offset + 8);
        }

        public override string ToString()
        {
            return $"[{Timestamp}] {Namespace}/{Topic} {Dimensions}: {Value}";
        }
    }
}
