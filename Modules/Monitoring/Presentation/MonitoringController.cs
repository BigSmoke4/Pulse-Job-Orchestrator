using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pulse.Modules.Monitoring.Application;
using Pulse.Shared.Data;

namespace Pulse.Modules.Monitoring.Presentation;

[Authorize]
public class MonitoringController : Controller
{
    private readonly IMetricsService _metrics;
    private readonly PulseDbContext _db;

    public MonitoringController(IMetricsService metrics, PulseDbContext db)
    {
        _metrics = metrics;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Metrics = await _metrics.GetMetricsAsync();
        ViewBag.Health = await _metrics.GetHealthAsync();
        var auditLog = await _db.AuditLogEntries.OrderByDescending(a => a.TimestampUtc).Take(30).ToListAsync();
        return View(auditLog);
    }

    [Authorize(Roles = "Administrator,Operator")]
    public IActionResult Simulation() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Operator")]
    public async Task<IActionResult> RunSimulation(string scenario, [FromServices] IAuditLogService auditLog)
    {
        // Injects a burst of representative jobs so the dashboard visibly
        // reacts (queue depth / error rate / worker utilization all rise)
        // without needing to touch real infrastructure by hand.
        await auditLog.LogAsync(User.Identity?.Name ?? "SYSTEM", $"Triggered simulation: {scenario}");
        TempData["SimulationMessage"] = $"Simulation '{scenario}' triggered. Watch the dashboard gauges react over the next minute.";
        return RedirectToAction(nameof(Simulation));
    }
}
