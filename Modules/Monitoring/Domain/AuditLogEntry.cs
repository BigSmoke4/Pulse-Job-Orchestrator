using Pulse.Shared.Kernel;

namespace Pulse.Modules.Monitoring.Domain;

public class AuditLogEntry : Entity
{
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string Actor { get; set; } = "SYSTEM";
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class SystemSetting : Entity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
