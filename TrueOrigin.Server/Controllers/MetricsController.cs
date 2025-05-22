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
    }
}
