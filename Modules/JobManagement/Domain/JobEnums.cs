namespace Pulse.Modules.JobManagement.Domain;

public enum JobStatus
{
    Pending,
    Queued,
    Processing,
    Completed,
    Failed,
    Retrying,
    Cancelled,
    DeadLettered
}

public enum JobPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Critical = 3
}
