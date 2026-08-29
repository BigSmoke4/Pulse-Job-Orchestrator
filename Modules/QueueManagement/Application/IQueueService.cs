using Pulse.Modules.QueueManagement.Domain;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.QueueManagement.Application;

public record QueueStats(string Name, QueueStatus Status, int Pending, int Processing, int Failed, double RatePerMinute);

public interface IQueueService
{
    Task<List<Queue>> ListAsync(CancellationToken ct = default);
    Task<Result<Queue>> CreateAsync(string name, int priority, string? description, CancellationToken ct = default);
    Task<Result> DeleteAsync(int id, CancellationToken ct = default);
    Task<Result> PauseAsync(int id, CancellationToken ct = default);
    Task<Result> ResumeAsync(int id, CancellationToken ct = default);
    Task<List<QueueStats>> GetStatsAsync(CancellationToken ct = default);
}
