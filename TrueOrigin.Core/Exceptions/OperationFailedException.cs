namespace TrueOrigin.Core.Exceptions
{
    internal class OperationFailedException : Exception
    {
        public OperationFailedException(string? message) : base(message)
        {
        }

        public OperationFailedException(string? message, Exception? innerException) : base(message, innerException)
        {
        }
    }
}
