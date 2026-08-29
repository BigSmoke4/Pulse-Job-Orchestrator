using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.WorkerManagement.Application;

namespace Pulse.Api;

[ApiController]
[Route("api/workers")]
[Authorize]
public class WorkersApiController : ControllerBase
{
    private readonly IWorkerService _workerService;
    public WorkersApiController(IWorkerService workerService) => _workerService = workerService;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _workerService.ListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var worker = await _workerService.GetAsync(id);
        return worker is null ? NotFound() : Ok(worker);
    }
}
