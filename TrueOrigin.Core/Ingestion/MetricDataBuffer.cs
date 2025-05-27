using System;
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
            if (Data.Dimensions is not null)
            {
                arrayPool.Return(Data.Dimensions);
            }
            Data.Dimensions = arrayPool.Rent(2);
            Data.Dimensions[0] = ("instance", instance);
            Data.Dimensions[1] = ("type", type);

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
            (Data.Dimensions, offset) = ReadTupleArray(offset, buffer);
            (var ticks, offset) = ReadLong(offset, buffer);
            Data.Timestamp = new DateTime(ticks, DateTimeKind.Utc);
            (Data.Value, offset) = ReadLong(offset, buffer);
        }

        private ((string, string)[], int) ReadTupleArray(int startOffset, ReadOnlySpan<byte> buffer)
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

            return (arr, offset);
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
            return Data.ToString();
        }
    }
}