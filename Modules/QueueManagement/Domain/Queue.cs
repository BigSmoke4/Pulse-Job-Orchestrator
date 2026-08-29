using Pulse.Shared.Kernel;

namespace Pulse.Modules.QueueManagement.Domain;

public enum QueueStatus { Active, Paused }

public class Queue : Entity
{
    public string Name { get; set; } = string.Empty;
    public int Priority { get; set; } = 1;
    public QueueStatus Status { get; set; } = QueueStatus.Active;
    public string? Description { get; set; }

    public void Pause() => Status = QueueStatus.Paused;
    public void Resume() => Status = QueueStatus.Active;
}
