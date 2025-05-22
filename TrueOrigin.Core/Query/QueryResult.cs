using Common.Core.Utils;

namespace TrueOrigin.Core.Query
{
    public class QueryResult
    {
        public QueryResult(IReadOnlyCollection<DataPoint> dataPoints, Optional<PagingToken> pagingToken)
        {
            DataPoints = dataPoints;
            PagingToken = pagingToken;
        }

        public IReadOnlyCollection<DataPoint> DataPoints { get; }
        public Optional<PagingToken> PagingToken { get; }
    }
}
