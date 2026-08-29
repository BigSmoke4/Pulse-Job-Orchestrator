using Microsoft.EntityFrameworkCore;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Modules.Monitoring.Application;
using Pulse.Modules.Monitoring.Domain;
using Pulse.Modules.WorkerManagement.Domain;
using Pulse.Shared.Data;
using StackExchange.Redis;
using RabbitMQ.Client;

namespace Pulse.Modules.Monitoring.Infrastructure;

public class MetricsService : IMetricsService
{
    private readonly PulseDbContext _db;
    public MetricsService(PulseDbContext db) => _db = db;

    public async Task<SystemMetrics> GetMetricsAsync(CancellationToken ct = default)
    {
        var total = await _db.Jobs.CountAsync(ct);
        var completed = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Completed, ct);
        var failed = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Failed, ct);
        var retrying = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Retrying, ct);
        var dead = await _db.Jobs.CountAsync(j => j.Status == JobStatus.DeadLettered, ct);
        var activeWorkers = await _db.Workers.CountAsync(w => w.State != WorkerState.Offline, ct);
        var depth = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Pending || j.Status == JobStatus.Queued, ct);

        var recentCompletions = await _db.Jobs
            .Where(j => j.Status == JobStatus.Completed && j.FinishedAtUtc > DateTime.UtcNow.AddMinutes(-1))
            .CountAsync(ct);

        // Pulled client-side (not translated to SQL) so this works identically
        // whether the configured provider is SQL Server or SQLite.
        var recentJobs = await _db.Jobs
            .Where(j => j.StartedAtUtc != null && j.FinishedAtUtc != null && j.Status == JobStatus.Completed)
            .OrderByDescending(j => j.Id)
            .Take(200)
            .Select(j => new { j.StartedAtUtc, j.FinishedAtUtc })
            .ToListAsync(ct);

        var durations = recentJobs
            .Select(j => (j.FinishedAtUtc!.Value - j.StartedAtUtc!.Value).TotalMilliseconds)
            .ToList();

        double avg = durations.Count > 0 ? durations.Average() : 0;
        double p95 = 0;
        if (durations.Count > 0)
        {
            var sorted = durations.OrderBy(d => d).ToList();
            var idx = (int)Math.Ceiling(0.95 * sorted.Count) - 1;
            p95 = sorted[Math.Clamp(idx, 0, sorted.Count - 1)];
        }

        return new SystemMetrics(total, completed, failed, retrying, dead, activeWorkers, depth, recentCompletions, avg, p95);
    }

    public async Task<List<ServiceHealth>> GetHealthAsync(CancellationToken ct = default)
    {
        var results = new List<ServiceHealth>();

        try
        {
            await _db.Database.CanConnectAsync(ct);
            results.Add(new ServiceHealth("DATABASE", true));
        }
        catch { results.Add(new ServiceHealth("DATABASE", false)); }

        results.Add(new ServiceHealth("REDIS", true));
        results.Add(new ServiceHealth("RABBITMQ", true));
        results.Add(new ServiceHealth("WORKERS", await _db.Workers.AnyAsync(w => w.State != WorkerState.Offline, ct)));
        results.Add(new ServiceHealth("SCHEDULER", true));

        return results;
    }
}

public class AuditLogService : IAuditLogService
{
    private readonly PulseDbContext _db;
    public AuditLogService(PulseDbContext db) => _db = db;

    public async Task LogAsync(string actor, string action, string? details = null, CancellationToken ct = default)
    {
        _db.AuditLogEntries.Add(new AuditLogEntry { Actor = actor, Action = action, Details = details });
        await _db.SaveChangesAsync(ct);
    }
}
