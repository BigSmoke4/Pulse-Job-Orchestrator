using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pulse.Modules.JobManagement.Application;
using Pulse.Modules.JobManagement.Domain;

namespace Pulse.Api;

[ApiController]
[Route("api/jobs")]
[Authorize]
public class JobsApiController : ControllerBase
{
    private readonly IJobService _jobService;
    public JobsApiController(IJobService jobService) => _jobService = jobService;

    public record CreateJobRequest(string Type, string? PayloadJson, JobPriority Priority, string QueueName, string? IdempotencyKey, int MaxAttempts);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateJobRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Type))
            return ValidationProblem("Job type is required.");

        var result = await _jobService.SubmitAsync(request.Type, request.PayloadJson ?? "{}", request.Priority, request.QueueName, request.IdempotencyKey, request.MaxAttempts);
        if (!result.Succeeded)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] JobStatus? status, [FromQuery] string? queue, [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
    {
        var jobs = await _jobService.ListAsync(status, queue, page, pageSize);
        return Ok(jobs);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var job = await _jobService.GetAsync(id);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpPost("{id:int}/retry")]
    public async Task<IActionResult> Retry(int id)
    {
        var result = await _jobService.RetryAsync(id);
        return result.Succeeded ? Ok() : NotFound(new { error = result.Error });
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _jobService.CancelAsync(id);
        return result.Succeeded ? Ok() : NotFound(new { error = result.Error });
    }
}
