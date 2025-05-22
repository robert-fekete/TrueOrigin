namespace TrueOrigin.Server.Common
{
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public string? PagingToken { get; set; }
    }
}
