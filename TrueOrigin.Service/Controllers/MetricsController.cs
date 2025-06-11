using Common.Core.Utils;
using Common.Primitives.Log;
using Microsoft.AspNetCore.Mvc;
using TrueOrigin.Core;
using TrueOrigin.Core.Query;
using TrueOrigin.Service.Common;

namespace TrueOrigin.Service.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MetricsController : Controller
    {
        private readonly IMetricsService service;
        private readonly ILogger logger;

        public MetricsController(IMetricsService service, ILogger logger)
        {
            this.service = service;
            this.logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<MetricTopic>>> GetMetricsClasses(CancellationToken cancellationToken)
        {
            var metrics = await service.QueryAllTopics(true, cancellationToken);

            return ApiResponse.Ok(metrics);
        }

        [HttpGet]
        [Route("all")]
        public async Task<ActionResult<IEnumerable<MetricTopic>>> GetAllMetricsClasses(CancellationToken cancellationToken)
        {
            var metrics = await service.QueryAllTopics(false, cancellationToken);

            return ApiResponse.Ok(metrics);
        }

        [HttpGet]
        [Route("data")]
        public async Task<ActionResult<PagedResult<DataPoint>>> GetMetrics([FromQuery] MetricQuery query, CancellationToken cancellationToken)
        {
            try
            {
                var pageSize = 100;
                Optional<PagingToken> pagingToken = Optional.Empty<PagingToken>();
                if (query.PagingToken is not null)
                {
                    var token = new PagingToken(query.PagingToken);
                    pagingToken = Optional.Of(token);
                }
                var allIdsRequired = query.DimensionIds is null;
                var requiredIds = new HashSet<long>(query.DimensionIds ?? new long[0]);

                var queryResult = await service.Query(query.MetricDefinitionId, query.From.UtcDateTime, query.To.UtcDateTime, query.Resolution, pagingToken, pageSize, cancellationToken);
                var responseData = new PagedResult<DataPoint>()
                {
                    Items = queryResult.DataPoints.Where(d => allIdsRequired || requiredIds.Contains(d.DimensionsId)),
                    PagingToken = queryResult.PagingToken.Map<string?>(p => p.EncodeToken()).OrElse(null)
                };
                return ApiResponse.Ok(responseData);
            }
            catch(TaskCanceledException)
            {
                await logger.LogWarningAsync($"Query was cancelled. React abort operation?", CancellationToken.None);
                return ApiResponse.Fail<PagedResult<DataPoint>>("task_canceled", "Task was cancelled by the client", 499);
            }
        }
    }
}
