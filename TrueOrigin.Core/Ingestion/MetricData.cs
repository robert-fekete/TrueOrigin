using System.Buffers.Binary;
using System.Text;

namespace TrueOrigin.Core.Ingestion
{
    public class MetricData : IMetricData
    {
        public MetricData()
        { }

        public MetricData(DateTime timestamp, long value, string @namespace, string topic, params (string, string)[] dimensions)
        {
            Namespace = @namespace;
            Topic = topic;
            Dimensions = dimensions;
            Timestamp = timestamp;
            Value = value;
        }

        public string Namespace { get; set; }
        public string Topic { get; set; }
        public (string, string)[] Dimensions { get; set; }
        public DateTime Timestamp { get; set; }
        public long Value { get; set; }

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
            offset = WriteTupleArray(offset, span, Dimensions);
            offset = WriteLong(offset, span, Timestamp.Ticks);
            offset = WriteLong(offset, span, Value);
            //Console.WriteLine(BitConverter.ToString(buffer[..estimatedSize].ToArray()));

            return offset;
        }

        private int WriteTupleArray(int startOffset, Span<byte> span, (string, string)[] values)
        {
            var offset = startOffset;
            BinaryPrimitives.WriteInt32BigEndian(span.Slice(offset), values.Length);
            offset += 4;
            foreach((var label, var value) in values)
            {
                offset = WriteString(offset, span, label);
                offset = WriteString(offset, span, value);
            }

            return offset;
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

        private int EstimateSize()
        {
            return Namespace.Length + Topic.Length + 2 * 4 + Dimensions.Sum(p => p.Item1.Length + p.Item2.Length + 2 * 4) + 4 + 2 * 8;
        }

        public override string ToString()
        {
            return $"[{Timestamp}] {Namespace}/{Topic} {string.Join(";", Dimensions.Select(p => $"{p.Item1}:{p.Item2}"))}: {Value}";
        }
    }
}
