namespace TrueOrigin.Core.Exceptions
{
    internal class OperationFailedException : Exception
    {
        public OperationFailedException(string? message) : base(message)
        {
        }
    }
}
