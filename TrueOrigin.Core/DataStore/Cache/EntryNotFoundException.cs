namespace TrueOrigin.Core.DataStore.Cache
{
    internal class EntryNotFoundException : Exception
    {
        public EntryNotFoundException(string? message) : base(message)
        {
        }
    }
}
