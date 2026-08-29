using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.Monitoring.Application;

namespace Pulse.Presentation;

[Authorize]
public class DashboardController : Controller
{
    private readonly IMetricsService _metrics;
    public DashboardController(IMetricsService metrics) => _metrics = metrics;

    public async Task<IActionResult> Index()
    {
        ViewBag.Metrics = await _metrics.GetMetricsAsync();
        ViewBag.Health = await _metrics.GetHealthAsync();
        return View();
    }
}
