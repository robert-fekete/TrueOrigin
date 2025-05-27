using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace TrueOrigin.Core.Ingestion
{
    public class MetricDataBuffer
    {
        private readonly ArrayPool<(string, string)> arrayPool = ArrayPool<(string, string)>.Shared;

        public MetricDataBuffer()
        {
            Data = new();
        }

        public MetricData Data { get; }

        public void Reset(string @namespace, string topic, string instance, string type, DateTime timestamp, long value)
        {
            ReturnDimensionsArray();

            Data.DimensionsArray = arrayPool.Rent(2);
            Data.DimensionsArray[0] = ("instance", instance);
            Data.DimensionsArray[1] = ("type", type);
            Data.DimensionsLength = 2;

            Data.Namespace = @namespace;
            Data.Topic = topic;
            Data.Timestamp = timestamp;
            Data.Value = value;
        }

        public void Deserialize(ReadOnlySpan<byte> buffer)
        {
            // Size was already read by the caller code
            var offset = 0;
            //Console.WriteLine(BitConverter.ToString(buffer[..70].ToArray()));
            (Data.Namespace, offset) = ReadString(offset, buffer);
            (Data.Topic, offset) = ReadString(offset, buffer);
            ReturnDimensionsArray();
            (Data.DimensionsArray, Data.DimensionsLength, offset) = ReadTupleArray(offset, buffer);
            (var ticks, offset) = ReadLong(offset, buffer);
            Data.Timestamp = new DateTime(ticks, DateTimeKind.Utc);
            (Data.Value, offset) = ReadLong(offset, buffer);
        }

        private ((string, string)[], int, int) ReadTupleArray(int startOffset, ReadOnlySpan<byte> buffer)
        {
            var offset = startOffset;
            var length = BinaryPrimitives.ReadInt32BigEndian(buffer.Slice(offset));
            offset += 4;
            var arr = arrayPool.Rent(length);
            for(int i = 0; i < length; i++)
            {
                (var label, offset) = ReadString(offset, buffer);
                (var value, offset) = ReadString(offset, buffer);

                arr[i] = (label, value);
            }

            return (arr, length, offset);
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

        private void ReturnDimensionsArray()
        {
            if (Data.DimensionsArray is not null)
            {
                arrayPool.Return(Data.DimensionsArray);
            }
        }

        public override string ToString()
        {
            return Data.ToString();
        }
    }
}