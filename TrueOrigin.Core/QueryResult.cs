namespace TrueOrigin.Core
{
    public class QueryResult
    {
        public QueryResult(IReadOnlyCollection<DataPoint> dataPoints, PagingToken? pagingToken)
        {
            DataPoints = dataPoints;
            PagingToken = pagingToken;
        }

        public IReadOnlyCollection<DataPoint> DataPoints { get; }
        public PagingToken? PagingToken { get; }
    }
}
