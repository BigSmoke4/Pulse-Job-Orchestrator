using Microsoft.EntityFrameworkCore;
using Pulse.Modules.JobManagement.Application;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Shared.Data;
using Pulse.Shared.Infrastructure;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.JobManagement.Infrastructure;

public class JobService : IJobService
{
    private readonly PulseDbContext _db;
    private readonly IJobQueuePublisher _publisher;
    private readonly IIdempotencyService _idempotency;

    public JobService(PulseDbContext db, IJobQueuePublisher publisher, IIdempotencyService idempotency)
    {
        _db = db;
        _publisher = publisher;
        _idempotency = idempotency;
    }

    public async Task<Result<Job>> SubmitAsync(string type, string payloadJson, JobPriority priority, string queueName, string? idempotencyKey, int maxAttempts, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await _db.Jobs.FirstOrDefaultAsync(j => j.IdempotencyKey == idempotencyKey, ct);
            if (existing is not null)
                return Result.Success(existing);
        }

        var job = Job.Create(type, payloadJson, priority, queueName, idempotencyKey, maxAttempts);
        _db.Jobs.Add(job);
        await _db.SaveChangesAsync(ct);

        job.MarkQueued();
        await _db.SaveChangesAsync(ct);

        _publisher.Publish(new JobQueueMessage(job.Id, job.Type, job.PayloadJson, job.QueueName, (int)job.Priority));

        return Result.Success(job);
    }

    public Task<Job?> GetAsync(int id, CancellationToken ct = default) =>
        _db.Jobs.Include(j => j.Attempts).FirstOrDefaultAsync(j => j.Id == id, ct);

    public async Task<List<Job>> ListAsync(JobStatus? status, string? queueName, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.Jobs.AsQueryable();
        if (status.HasValue) query = query.Where(j => j.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(queueName)) query = query.Where(j => j.QueueName == queueName);

        return await query
            .OrderByDescending(j => j.Id)
            .Skip(Math.Max(0, page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
    }

    public async Task<Result> RetryAsync(int id, CancellationToken ct = default)
    {
        var job = await _db.Jobs.FindAsync(new object?[] { id }, ct);
        if (job is null) return Result.Failure("Job not found");

        job.Status = JobStatus.Queued;
        job.LastError = null;
        await _db.SaveChangesAsync(ct);

        _publisher.Publish(new JobQueueMessage(job.Id, job.Type, job.PayloadJson, job.QueueName, (int)job.Priority));
        return Result.Success();
    }

    public async Task<Result> CancelAsync(int id, CancellationToken ct = default)
    {
        var job = await _db.Jobs.FindAsync(new object?[] { id }, ct);
        if (job is null) return Result.Failure("Job not found");
        job.MarkCancelled();
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public Task<int> CountAsync(JobStatus? status = null, CancellationToken ct = default) =>
        status.HasValue ? _db.Jobs.CountAsync(j => j.Status == status.Value, ct) : _db.Jobs.CountAsync(ct);

    public Task<List<Job>> GetDeadLetterJobsAsync(CancellationToken ct = default) =>
        _db.Jobs.Where(j => j.Status == JobStatus.DeadLettered).OrderByDescending(j => j.Id).ToListAsync(ct);
}
