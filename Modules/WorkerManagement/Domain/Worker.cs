using Pulse.Shared.Kernel;

namespace Pulse.Modules.WorkerManagement.Domain;

public enum WorkerState { Online, Busy, Idle, Offline, Draining }

public class Worker : Entity
{
    public string Name { get; set; } = string.Empty;
    public WorkerState State { get; set; } = WorkerState.Offline;
    public int JobsProcessed { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastHeartbeatUtc { get; set; }

    public List<WorkerHeartbeat> Heartbeats { get; set; } = new();

    public bool IsStale(TimeSpan threshold) =>
        !LastHeartbeatUtc.HasValue || DateTime.UtcNow - LastHeartbeatUtc.Value > threshold;
}

public class WorkerHeartbeat : Entity
{
    public int WorkerId { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public double CpuPercent { get; set; }
    public double MemoryPercent { get; set; }
}
