namespace TrueOrigin.Core.Exceptions
{
    internal class DataCorruptionException : Exception
    {
        public DataCorruptionException(string? fileType, string name, string filePath, string reason)
            : base($"Data is corrupted in the {name} part of a {fileType} file: {filePath}")
        {
            FileType = fileType;
            Name = name;
            FilePath = filePath;
            Reason = reason;
        }

        public string? FileType { get; }
        public string Name { get; }
        public string FilePath { get; }
        public string Reason { get; }
    }
}
