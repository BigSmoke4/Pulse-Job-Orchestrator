using Pulse.Shared.Kernel;

namespace Pulse.Modules.JobManagement.Domain;

/// <summary>
/// An immutable record of a single execution attempt of a Job, used to
/// render the execution timeline on the job details page and to feed
/// the audit log / monitoring metrics.
/// </summary>
public class JobAttempt : Entity
{
    public int JobId { get; set; }
    public int AttemptNumber { get; set; }
    public string? WorkerId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public bool Succeeded { get; set; }
    public string? Error { get; set; }

    public double? DurationMs =>
        FinishedAtUtc.HasValue ? (FinishedAtUtc.Value - StartedAtUtc).TotalMilliseconds : null;
}
