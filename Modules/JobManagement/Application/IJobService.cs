using Pulse.Modules.JobManagement.Domain;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.JobManagement.Application;

/// <summary>
/// The only surface other modules (Monitoring, Scheduling, the API) are
/// allowed to call into JobManagement through - internal entities and the
/// EF Core repository are never exposed outside this module.
/// </summary>
public interface IJobService
{
    Task<Result<Job>> SubmitAsync(string type, string payloadJson, JobPriority priority, string queueName, string? idempotencyKey, int maxAttempts, CancellationToken ct = default);
    Task<Job?> GetAsync(int id, CancellationToken ct = default);
    Task<List<Job>> ListAsync(JobStatus? status, string? queueName, int page, int pageSize, CancellationToken ct = default);
    Task<Result> RetryAsync(int id, CancellationToken ct = default);
    Task<Result> CancelAsync(int id, CancellationToken ct = default);
    Task<int> CountAsync(JobStatus? status = null, CancellationToken ct = default);
    Task<List<Job>> GetDeadLetterJobsAsync(CancellationToken ct = default);
}
