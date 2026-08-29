using Pulse.Shared.Kernel;

namespace Pulse.Modules.Scheduling.Domain;

public enum ScheduleType { Once, Daily, Weekly, Monthly, Cron }

public class ScheduledJob : Entity
{
    public string Name { get; set; } = string.Empty;
    public string JobType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public ScheduleType ScheduleType { get; set; }
    public string? CronExpression { get; set; }
    public DateTime? RunAtUtc { get; set; }
    public DateTime? NextRunAtUtc { get; set; }
    public DateTime? LastRunAtUtc { get; set; }
    public bool Enabled { get; set; } = true;
}
