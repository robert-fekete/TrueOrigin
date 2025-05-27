using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace TrueOrigin.Core.Ingestion
{
    public class MetricDataBuilder
    {
        private readonly ArrayPool<(string, string)> arrayPool = ArrayPool<(string, string)>.Shared;

        private string @namespace;
        private string topic;
        private (string, string)[] dimensions;
        private int dimensionsLength;
        private DateTime timestamp;
        private long value;

        public void Reset(DateTime timestamp, long value)
        {
            this.timestamp = timestamp;
            this.value = value;
        }

        public void Reset(DateTime timestamp, long value, string @namespace, string topic)
        {
            this.@namespace = @namespace;
            this.topic = topic;
            this.timestamp = timestamp;
            this.value = value;
        }

        public void Reset(DateTime timestamp, long value, string @namespace, string topic, (string, string) dimension)
        {
            ReturnDimensionsArray();

            var count = 1;
            dimensions = arrayPool.Rent(count);
            dimensions[0] = dimension;
            dimensionsLength = count;

            Reset(timestamp, value, @namespace, topic);
        }

        public void Reset(DateTime timestamp, long value, string @namespace, string topic, (string, string) dimension1, (string, string) dimension2)
        {
            ReturnDimensionsArray();

            var count = 2;
            dimensions = arrayPool.Rent(count);
            dimensions[0] = dimension1;
            dimensions[1] = dimension2;
            dimensionsLength = count;

            Reset(timestamp, value, @namespace, topic);
        }

        public void Reset(DateTime timestamp, long value, string @namespace, string topic, (string, string) dimension1, (string, string) dimension2, (string, string) dimension3)
        {
            ReturnDimensionsArray();

            var count = 3;
            dimensions = arrayPool.Rent(count);
            dimensions[0] = dimension1;
            dimensions[1] = dimension2;
            dimensions[2] = dimension3;
            dimensionsLength = count;

            Reset(timestamp, value, @namespace, topic);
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
            offset = WriteString(offset, span, @namespace);
            offset = WriteString(offset, span, topic);
            offset = WriteTupleArray(offset, span, dimensions.AsSpan(0, dimensionsLength));
            offset = WriteLong(offset, span, timestamp.Ticks);
            offset = WriteLong(offset, span, value);
            //Console.WriteLine(BitConverter.ToString(buffer[..estimatedSize].ToArray()));

            return offset;
        }

        private int WriteTupleArray(int startOffset, Span<byte> span, ReadOnlySpan<(string, string)> values)
        {
            var stringStartOffset = startOffset + 4;
            var offset = stringStartOffset;
            foreach((var label, var value) in values)
            {
                if (offset != stringStartOffset)
                {
                    Encoding.UTF8.GetBytes(";", span.Slice(offset));
                    offset++;
                }
                var count = Encoding.UTF8.GetBytes(label, span.Slice(offset));
                offset += count;
                Encoding.UTF8.GetBytes(":", span.Slice(offset));
                offset++;
                count = Encoding.UTF8.GetBytes(value, span.Slice(offset));
                offset += count;
            }

            var size = offset - stringStartOffset;
            BinaryPrimitives.WriteInt32BigEndian(span.Slice(startOffset), size);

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
            var arraySize = 4;
            foreach ((var label, var value) in dimensions.AsSpan(0, dimensionsLength))
            {
                arraySize += label.Length;
                arraySize += value.Length;
                arraySize += 4;
            }
            return @namespace.Length + topic.Length + 2 * 4 + arraySize + 2 * 8;
        }

        private void ReturnDimensionsArray()
        {
            if (dimensions is not null)
            {
                arrayPool.Return(dimensions);
            }
        }

        public override string ToString()
        {
            return $"[{timestamp}] {@namespace}/{topic} {string.Join(";", dimensions?.Take(dimensionsLength).Select(p => $"{p.Item1}:{p.Item2}") ?? new string[0])}: {value}";
        }
    }
}