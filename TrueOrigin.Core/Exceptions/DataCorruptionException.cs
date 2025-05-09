namespace TrueOrigin.Core.Exceptions
{
    internal class DataCorruptionException : Exception
    {
        public DataCorruptionException(string? fileType, string filePart, string filePath, string reason)
            : base($"{reason}. Data is corrupted in the {filePart} part of a {fileType} file: {filePath}")
        {
            FileType = fileType;
            FilePart = filePart;
            FilePath = filePath;
            Reason = reason;
        }

        public string? FileType { get; }
        public string FilePart { get; }
        public string FilePath { get; }
        public string Reason { get; }
    }
}
