using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.Monitoring.Application;

namespace Pulse.Api;

[ApiController]
[Route("api")]
public class SystemApiController : ControllerBase
{
    private readonly IMetricsService _metrics;
    public SystemApiController(IMetricsService metrics) => _metrics = metrics;

    [HttpGet("monitoring/metrics")]
    public async Task<IActionResult> Metrics() => Ok(await _metrics.GetMetricsAsync());

    [HttpGet("system/health")]
    public async Task<IActionResult> Health()
    {
        var health = await _metrics.GetHealthAsync();
        var allOnline = health.All(h => h.Online);
        return StatusCode(allOnline ? 200 : 503, health);
    }
}
