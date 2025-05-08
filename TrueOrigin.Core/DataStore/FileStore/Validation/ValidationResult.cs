namespace TrueOrigin.Core.DataStore.FileStore.Validation
{
    internal class ValidationResult
    {
        public ValidationResult(bool result, string name, string reason)
        {
            IsValid = result;
            Name = name;
            Reason = reason;
        }

        public bool IsValid { get; }
        public string Reason { get; }
        public string Name { get; internal set; }

        public static ValidationResult FromError(bool error, string name, string reason) => new ValidationResult(error, name, reason);
        public static ValidationResult ValidResult => new ValidationResult(true, "OK", "OK");
    }
}
