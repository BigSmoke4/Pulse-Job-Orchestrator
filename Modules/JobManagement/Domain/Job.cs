using Pulse.Shared.Kernel;

namespace Pulse.Modules.JobManagement.Domain;

/// <summary>
/// A unit of work submitted to Pulse. The Job aggregate owns its own
/// state-machine transitions so that "how a job may legally change state"
/// lives in one place instead of being scattered across controllers.
/// </summary>
public class Job : Entity
{
    public string Type { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public JobStatus Status { get; set; } = JobStatus.Pending;
    public JobPriority Priority { get; set; } = JobPriority.Normal;

    public string QueueName { get; set; } = "DEFAULT";
    public string? IdempotencyKey { get; set; }

    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 5;

    public string? WorkerId { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public string? LastError { get; set; }

    public List<JobAttempt> Attempts { get; set; } = new();

    public static Job Create(string type, string payloadJson, JobPriority priority, string queueName, string? idempotencyKey, int maxAttempts)
    {
        return new Job
        {
            Type = type,
            PayloadJson = payloadJson,
            Priority = priority,
            QueueName = queueName,
            IdempotencyKey = idempotencyKey,
            MaxAttempts = maxAttempts <= 0 ? 5 : maxAttempts,
            Status = JobStatus.Pending
        };
    }

    public bool CanRetry => AttemptCount < MaxAttempts;

    public void MarkQueued() => Status = JobStatus.Queued;

    public void MarkProcessing(string workerId)
    {
        Status = JobStatus.Processing;
        WorkerId = workerId;
        StartedAtUtc = DateTime.UtcNow;
        AttemptCount++;
    }

    public void MarkCompleted()
    {
        Status = JobStatus.Completed;
        FinishedAtUtc = DateTime.UtcNow;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        LastError = error;
        FinishedAtUtc = DateTime.UtcNow;
        Status = CanRetry ? JobStatus.Retrying : JobStatus.DeadLettered;
    }

    public void MarkCancelled() => Status = JobStatus.Cancelled;
}
