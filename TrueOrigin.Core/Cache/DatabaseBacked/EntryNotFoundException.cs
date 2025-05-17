namespace TrueOrigin.Core.Cache.DatabaseBacked
{
    internal class EntryNotFoundException : Exception
    {
        public EntryNotFoundException(string? message) : base(message)
        {
        }
    }
}
