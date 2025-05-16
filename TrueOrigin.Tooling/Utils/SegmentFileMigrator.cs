using System.Buffers.Binary;
using TrueOrigin.Core.DataStore.FileStore.Serialization;

namespace TrueOrigin.Tooling.Utils
{
    internal class SegmentFileMigrator
    {
        public void MigrateFiles(string folder)
        {
            foreach(var filePath in  Directory.GetFiles(folder))
            {
                MigrateFile(filePath);
            }
        }

        private void MigrateFile(string filePath)
        {
            var tempFilePath = filePath.Replace(".bin", "_temp.bin");
            File.Move(filePath, tempFilePath);
            var buffer = new byte[1024];
            using (var source = new FileStream(tempFilePath, FileMode.Open))
            using (var destination = new FileStream(filePath, FileMode.Create))
            {
                // Copying metadata
                source.Read(buffer, 0, 2);
                destination.Write(buffer, 0, 2);

                // Adding new metadata
                buffer[0] = filePath.Contains("sealed") ? (byte)1 : (byte)0; // IsSealed
                buffer[1] = 0; // Reserved
                destination.Write(buffer, 0, 2);

                // Copying header
                source.Read(buffer, 0, 12); // Record size + last bucket start
                destination.Write(buffer, 0, 12);
                
                source.Read(buffer, 0, 4); // Last bucket offset
                var offset = BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(0, 4));
                var newOffset = offset + 26; // Header size grew from 22 to 48
                BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(0, 4), newOffset);
                destination.Write(buffer, 0, 4);

                source.Read(buffer, 0, 4); // Number of items in last bucket
                destination.Write(buffer, 0, 4);

                // Adding header terminator
                destination.Write(SegmentFileHeaderSerializerV1.HEADER_TERMINATOR, 0, 6);

                // Adding padding
                Array.Fill<byte>(buffer, 0);
                destination.Write(buffer, 0, 18);

                while (source.Position < source.Length)
                {
                    source.Read(buffer, 0, MetricBucketBuffer.TOTAL_SIZE);
                    destination.Write(buffer, 0, MetricBucketBuffer.TOTAL_SIZE);
                }
            }

            File.Delete(tempFilePath);
        }
    }
}
