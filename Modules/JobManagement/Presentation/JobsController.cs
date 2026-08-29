using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.JobManagement.Application;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Modules.Monitoring.Application;

namespace Pulse.Modules.JobManagement.Presentation;

[Authorize]
public class JobsController : Controller
{
    private readonly IJobService _jobService;
    private readonly IAuditLogService _auditLog;

    public JobsController(IJobService jobService, IAuditLogService auditLog)
    {
        _jobService = jobService;
        _auditLog = auditLog;
    }

    public async Task<IActionResult> Index(JobStatus? status, string? queue, int page = 1)
    {
        ViewBag.Status = status;
        ViewBag.Queue = queue;
        ViewBag.Page = page;
        var jobs = await _jobService.ListAsync(status, queue, page, 25);
        return View(jobs);
    }

    public async Task<IActionResult> Details(int id)
    {
        var job = await _jobService.GetAsync(id);
        if (job is null) return NotFound();
        return View(job);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Operator")]
    public async Task<IActionResult> Create(string type, string queueName, JobPriority priority, string? idempotencyKey, string? payloadJson, int maxAttempts = 5)
    {
        var result = await _jobService.SubmitAsync(type, payloadJson ?? "{}", priority, queueName, idempotencyKey, maxAttempts);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Could not submit job");
            return View();
        }

        await _auditLog.LogAsync(User.Identity?.Name ?? "SYSTEM", $"Created JOB-{result.Value!.Id}", type);
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Operator")]
    public async Task<IActionResult> Retry(int id)
    {
        await _jobService.RetryAsync(id);
        await _auditLog.LogAsync(User.Identity?.Name ?? "SYSTEM", $"Retried JOB-{id}");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Operator")]
    public async Task<IActionResult> Cancel(int id)
    {
        await _jobService.CancelAsync(id);
        await _auditLog.LogAsync(User.Identity?.Name ?? "SYSTEM", $"Cancelled JOB-{id}");
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> DeadLetter()
    {
        var jobs = await _jobService.GetDeadLetterJobsAsync();
        return View(jobs);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteDeadLetter(int id)
    {
        await _jobService.CancelAsync(id);
        await _auditLog.LogAsync(User.Identity?.Name ?? "SYSTEM", $"Deleted dead-letter JOB-{id}");
        return RedirectToAction(nameof(DeadLetter));
    }
}
