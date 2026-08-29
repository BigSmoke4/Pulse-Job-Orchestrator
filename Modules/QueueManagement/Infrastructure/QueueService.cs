using Microsoft.EntityFrameworkCore;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Modules.QueueManagement.Application;
using Pulse.Modules.QueueManagement.Domain;
using Pulse.Shared.Data;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.QueueManagement.Infrastructure;

public class QueueService : IQueueService
{
    private readonly PulseDbContext _db;
    public QueueService(PulseDbContext db) => _db = db;

    public Task<List<Queue>> ListAsync(CancellationToken ct = default) =>
        _db.Queues.OrderBy(q => q.Name).ToListAsync(ct);

    public async Task<Result<Queue>> CreateAsync(string name, int priority, string? description, CancellationToken ct = default)
    {
        if (await _db.Queues.AnyAsync(q => q.Name == name, ct))
            return Result.Failure<Queue>("A queue with that name already exists");

        var queue = new Queue { Name = name, Priority = priority, Description = description };
        _db.Queues.Add(queue);
        await _db.SaveChangesAsync(ct);
        return Result.Success(queue);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken ct = default)
    {
        var queue = await _db.Queues.FindAsync(new object?[] { id }, ct);
        if (queue is null) return Result.Failure("Queue not found");
        _db.Queues.Remove(queue);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> PauseAsync(int id, CancellationToken ct = default)
    {
        var queue = await _db.Queues.FindAsync(new object?[] { id }, ct);
        if (queue is null) return Result.Failure("Queue not found");
        queue.Pause();
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> ResumeAsync(int id, CancellationToken ct = default)
    {
        var queue = await _db.Queues.FindAsync(new object?[] { id }, ct);
        if (queue is null) return Result.Failure("Queue not found");
        queue.Resume();
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<List<QueueStats>> GetStatsAsync(CancellationToken ct = default)
    {
        var queues = await _db.Queues.ToListAsync(ct);
        var stats = new List<QueueStats>();
        foreach (var q in queues)
        {
            var pending = await _db.Jobs.CountAsync(j => j.QueueName == q.Name && (j.Status == JobStatus.Pending || j.Status == JobStatus.Queued), ct);
            var processing = await _db.Jobs.CountAsync(j => j.QueueName == q.Name && j.Status == JobStatus.Processing, ct);
            var failed = await _db.Jobs.CountAsync(j => j.QueueName == q.Name && (j.Status == JobStatus.Failed || j.Status == JobStatus.DeadLettered), ct);
            var completedRecently = await _db.Jobs.CountAsync(j => j.QueueName == q.Name && j.Status == JobStatus.Completed && j.FinishedAtUtc > DateTime.UtcNow.AddMinutes(-1), ct);
            stats.Add(new QueueStats(q.Name, q.Status, pending, processing, failed, completedRecently));
        }
        return stats;
    }
}
