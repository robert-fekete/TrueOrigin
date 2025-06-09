namespace TrueOrigin.Service.Common
{
    public class PagedResult<T>
    {
        public IEnumerable<T> Items { get; set; }
        public string? PagingToken { get; set; }
    }
}
