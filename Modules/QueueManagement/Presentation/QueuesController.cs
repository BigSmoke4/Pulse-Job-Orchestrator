using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.QueueManagement.Application;

namespace Pulse.Modules.QueueManagement.Presentation;

[Authorize]
public class QueuesController : Controller
{
    private readonly IQueueService _queueService;
    public QueuesController(IQueueService queueService) => _queueService = queueService;

    public async Task<IActionResult> Index()
    {
        var stats = await _queueService.GetStatsAsync();
        return View(stats);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create(string name, int priority, string? description)
    {
        await _queueService.CreateAsync(name, priority, description);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Operator")]
    public async Task<IActionResult> Pause(int id)
    {
        await _queueService.PauseAsync(id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Operator")]
    public async Task<IActionResult> Resume(int id)
    {
        await _queueService.ResumeAsync(id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Delete(int id)
    {
        await _queueService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
