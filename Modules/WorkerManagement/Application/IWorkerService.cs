using Pulse.Modules.WorkerManagement.Domain;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.WorkerManagement.Application;

public interface IWorkerService
{
    Task<List<Worker>> ListAsync(CancellationToken ct = default);
    Task<Worker?> GetAsync(int id, CancellationToken ct = default);
    Task<Worker> RegisterOrUpdateAsync(string name, CancellationToken ct = default);
    Task RecordHeartbeatAsync(string name, double cpu, double memory, CancellationToken ct = default);
    Task MarkJobProcessedAsync(string name, CancellationToken ct = default);
    Task<int> DetectOfflineWorkersAsync(TimeSpan staleThreshold, CancellationToken ct = default);
}
