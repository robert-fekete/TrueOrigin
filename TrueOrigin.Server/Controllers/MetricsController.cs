using Common.Core.Utils;
using Microsoft.AspNetCore.Mvc;
using TrueOrigin.Core;
using TrueOrigin.Core.Catalog;
using TrueOrigin.Core.Query;
using TrueOrigin.Server.Common;

namespace TrueOrigin.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MetricsController : Controller
    {
        private readonly IMetricsService service;

        public MetricsController(IMetricsService service)
        {
            this.service = service;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<MetricTopic>>> GetMetricsClasses(CancellationToken cancellationToken)
        {
            var metrics = await service.QueryAllTopics(cancellationToken);

            return ApiResponse.Ok(metrics);
        }

        [HttpGet]
        [Route("data")]
        public async Task<ActionResult<PagedResult<DataPoint>>> GetMetrics([FromQuery] MetricQuery query, CancellationToken cancellationToken)
        {
            var pageSize = 100;
            Optional<PagingToken> pagingToken = Optional.Empty<PagingToken>();
            if (query.PagingToken is not null)
            {
                var token = new PagingToken(query.PagingToken);
                pagingToken = Optional.Of(token);
            }
            var requiredIds = new HashSet<long>(query.DimensionIds);
            var queryResult = await service.Query(query.MetricDefinitionId, query.From, query.To, query.Resolution, pagingToken, pageSize, cancellationToken);
            var responseData = new PagedResult<DataPoint>()
            {
                Items = queryResult.DataPoints.Where(d => requiredIds.Contains(d.MetricDefinitionId)),
                PagingToken = queryResult.PagingToken.Map<string?>(p => p.EncodeToken()).OrElse(null)
            };
            return ApiResponse.Ok(responseData);
        }
    }
}
