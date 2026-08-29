using Microsoft.EntityFrameworkCore;
using Pulse.Modules.WorkerManagement.Application;
using Pulse.Modules.WorkerManagement.Domain;
using Pulse.Shared.Data;

namespace Pulse.Modules.WorkerManagement.Infrastructure;

public class WorkerService : IWorkerService
{
    private readonly PulseDbContext _db;
    public WorkerService(PulseDbContext db) => _db = db;

    public Task<List<Worker>> ListAsync(CancellationToken ct = default) =>
        _db.Workers.OrderBy(w => w.Name).ToListAsync(ct);

    public Task<Worker?> GetAsync(int id, CancellationToken ct = default) =>
        _db.Workers.Include(w => w.Heartbeats).FirstOrDefaultAsync(w => w.Id == id, ct);

    public async Task<Worker> RegisterOrUpdateAsync(string name, CancellationToken ct = default)
    {
        var worker = await _db.Workers.FirstOrDefaultAsync(w => w.Name == name, ct);
        if (worker is null)
        {
            worker = new Worker { Name = name, State = WorkerState.Online, StartedAtUtc = DateTime.UtcNow };
            _db.Workers.Add(worker);
        }
        else
        {
            worker.State = WorkerState.Online;
        }
        await _db.SaveChangesAsync(ct);
        return worker;
    }

    public async Task RecordHeartbeatAsync(string name, double cpu, double memory, CancellationToken ct = default)
    {
        var worker = await _db.Workers.FirstOrDefaultAsync(w => w.Name == name, ct);
        if (worker is null) return;

        worker.LastHeartbeatUtc = DateTime.UtcNow;
        worker.State = worker.State == WorkerState.Draining ? WorkerState.Draining : WorkerState.Idle;
        _db.WorkerHeartbeats.Add(new WorkerHeartbeat { WorkerId = worker.Id, CpuPercent = cpu, MemoryPercent = memory });
        await _db.SaveChangesAsync(ct);
    }

    public async Task MarkJobProcessedAsync(string name, CancellationToken ct = default)
    {
        var worker = await _db.Workers.FirstOrDefaultAsync(w => w.Name == name, ct);
        if (worker is null) return;
        worker.JobsProcessed++;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<int> DetectOfflineWorkersAsync(TimeSpan staleThreshold, CancellationToken ct = default)
    {
        var workers = await _db.Workers.Where(w => w.State != WorkerState.Offline).ToListAsync(ct);
        var offlined = 0;
        foreach (var w in workers)
        {
            if (w.IsStale(staleThreshold))
            {
                w.State = WorkerState.Offline;
                offlined++;
            }
        }
        if (offlined > 0) await _db.SaveChangesAsync(ct);
        return offlined;
    }
}
