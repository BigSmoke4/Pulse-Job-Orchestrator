using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.QueueManagement.Application;

namespace Pulse.Api;

[ApiController]
[Route("api/queues")]
[Authorize]
public class QueuesApiController : ControllerBase
{
    private readonly IQueueService _queueService;
    public QueuesApiController(IQueueService queueService) => _queueService = queueService;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _queueService.GetStatsAsync());

    public record CreateQueueRequest(string Name, int Priority, string? Description);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateQueueRequest request)
    {
        var result = await _queueService.CreateAsync(request.Name, request.Priority, request.Description);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
