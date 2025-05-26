using TrueOrigin.Core;

namespace TrueOrigin.Server.Common
{
    public class MetricQuery
    {
        public long MetricDefinitionId { get; set; }
        public long[]? DimensionIds { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public BucketSize Resolution { get; set; }
        public string? PagingToken { get; set; }
    }
}
