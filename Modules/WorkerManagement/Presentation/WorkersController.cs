using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.WorkerManagement.Application;

namespace Pulse.Modules.WorkerManagement.Presentation;

[Authorize]
public class WorkersController : Controller
{
    private readonly IWorkerService _workerService;
    public WorkersController(IWorkerService workerService) => _workerService = workerService;

    public async Task<IActionResult> Index()
    {
        var workers = await _workerService.ListAsync();
        return View(workers);
    }

    public async Task<IActionResult> Details(int id)
    {
        var worker = await _workerService.GetAsync(id);
        if (worker is null) return NotFound();
        return View(worker);
    }
}
