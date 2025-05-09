using System.IO.MemoryMappedFiles;
using TrueOrigin.Core.Exceptions;

namespace TrueOrigin.Core.DataStore.FileStore.Serialization
{
    internal class SafeMemoryMappedFileReader
    {
        private readonly MemoryMappedViewAccessor accessor;
        private readonly int fileBeginning;
        private readonly int bufferSize;
        private readonly string filePath;
        private readonly int length = 0;
        private readonly byte[] buffer;

        public SafeMemoryMappedFileReader(MemoryMappedViewAccessor accessor, int start, long expectedLength, int bufferSize, string filePath)
        {
            this.accessor = accessor;
            this.fileBeginning = start;
            this.bufferSize = bufferSize;
            this.filePath = filePath;
            length = (int) Math.Min(expectedLength, accessor.Capacity);

            buffer = new byte[this.bufferSize];
        }

        /// <param name="callback">Should return true if the processing should stop</param>
        public int BatchedRead(int startOffset, int recordSize, Func<ReadOnlyMemory<byte>, bool> callback)
        {
            var lastOffset = 0;
            for (var offset = startOffset; offset < length; offset += buffer.Length)
            {
                var readAsk = Math.Min(length - offset, buffer.Length);
                var readCount = accessor.ReadArray(offset + fileBeginning, buffer, 0, readAsk);

                if (readCount % recordSize != 0)
                {
                    throw new DataCorruptionException("Segment file", "Last bucket", filePath, "Read count is not a multiple of Record Size");
                }

                for (int bufferOffset = 0; bufferOffset < readCount; bufferOffset += recordSize)
                {
                    lastOffset = offset + bufferOffset;
                    var currentRecord = buffer.AsMemory(bufferOffset, recordSize);

                    var shouldBreak = callback(currentRecord);
                    if (shouldBreak)
                    {
                        return lastOffset;
                    }
                }
            }

            return lastOffset >= length ? -1 : lastOffset;
        }

        public (int Offset, ReadOnlyMemory<byte> Data) ReadRaw(int offset, int length)
        {
            if (offset >= accessor.Capacity)
            {
                throw new IndexOutOfRangeException($"Offset {offset} is outside of the file. Capacity[{accessor.Capacity}]");
            }

            var safeLength = Math.Min(buffer.Length, length);
            var readCount = accessor.ReadArray(offset, buffer, 0, safeLength);

            var resultLength = Math.Min(readCount, safeLength);
            return (offset + resultLength, buffer.AsMemory(0, resultLength));
        }
    }
}
