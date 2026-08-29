using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pulse.Modules.Scheduling.Application;
using Pulse.Modules.Scheduling.Domain;
using Pulse.Shared.Data;

namespace Pulse.Modules.Scheduling.Presentation;

[Authorize]
public class SchedulerController : Controller
{
    private readonly PulseDbContext _db;
    private readonly IScheduleCalculator _calculator;

    public SchedulerController(PulseDbContext db, IScheduleCalculator calculator)
    {
        _db = db;
        _calculator = calculator;
    }

    public async Task<IActionResult> Index()
    {
        var jobs = await _db.ScheduledJobs.OrderBy(s => s.NextRunAtUtc).ToListAsync();
        return View(jobs);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create(string name, string jobType, ScheduleType scheduleType, DateTime? runAtUtc, string? cronExpression)
    {
        var scheduled = new ScheduledJob
        {
            Name = name,
            JobType = jobType,
            ScheduleType = scheduleType,
            RunAtUtc = runAtUtc,
            CronExpression = cronExpression,
            Enabled = true
        };
        scheduled.NextRunAtUtc = _calculator.ComputeNextRun(scheduled, DateTime.UtcNow);

        _db.ScheduledJobs.Add(scheduled);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Toggle(int id)
    {
        var scheduled = await _db.ScheduledJobs.FindAsync(id);
        if (scheduled is not null)
        {
            scheduled.Enabled = !scheduled.Enabled;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
