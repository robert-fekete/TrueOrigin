using TrueOrigin.Core;

namespace TrueOrigin.Service.Common
{
    public class MetricQuery
    {
        public long MetricDefinitionId { get; set; }
        public long[]? DimensionIds { get; set; }
        public DateTimeOffset From { get; set; }
        public DateTimeOffset To { get; set; }
        public BucketSize Resolution { get; set; }
        public string? PagingToken { get; set; }
    }
}
