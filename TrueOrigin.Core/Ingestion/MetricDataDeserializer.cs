using System.Buffers.Binary;
using System.Text;

namespace TrueOrigin.Core.Ingestion
{
    public class MetricDataDeserializer
    {
        public void Deserialize(ReadOnlySpan<byte> buffer, MetricData metricData)
        {
            // Size was already read by the caller code
            var offset = 0;
            //Console.WriteLine(BitConverter.ToString(buffer[..70].ToArray()));
            (var @namespace, offset) = ReadString(offset, buffer);
            (var topic, offset) = ReadString(offset, buffer);
            (var dimensions, offset) = ReadString(offset, buffer);
            (var ticks, offset) = ReadLong(offset, buffer);
            var timestamp = new DateTime(ticks, DateTimeKind.Utc);
            (var value, offset) = ReadLong(offset, buffer);

            metricData.Reset(timestamp, value, @namespace, topic, dimensions);
        }

        private (string, int) ReadString(int offset, ReadOnlySpan<byte> span)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(span.Slice(offset));
            var value = Encoding.UTF8.GetString(span.Slice(offset + 4, length));

            return (value, offset + 4 + length);
        }

        private (long, int) ReadLong(int offset, ReadOnlySpan<byte> span)
        {
            var value = BinaryPrimitives.ReadInt64BigEndian(span.Slice(offset));
            return (value, offset + 8);
        }
    }
}
