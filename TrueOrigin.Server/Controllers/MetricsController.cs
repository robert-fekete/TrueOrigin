using Microsoft.AspNetCore.Mvc;
using TrueOrigin.Server.Common;

namespace TrueOrigin.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MetricsController : Controller
    {
        [HttpGet]
        public async Task<ActionResult<List<MetricsClass>>> GetMetricsClasses()
        {
            var metrics = new List<MetricsClass>()
            {
                new MetricsClass
                {
                    Id = 1,
                    Namespace = "True Origin",
                    Topic = "Metrics Client"
                },
                new MetricsClass
                {
                    Id = 2,
                    Namespace = "True Origin",
                    Topic = "Metrics Server"
                }
            };

            return ApiResponse.Ok(metrics);
        }
    }
}
