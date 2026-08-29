namespace Pulse.Modules.Monitoring.Application;

public record SystemMetrics(
    int TotalJobs,
    int CompletedJobs,
    int FailedJobs,
    int RetryingJobs,
    int DeadLetteredJobs,
    int ActiveWorkers,
    int TotalQueueDepth,
    double JobsPerMinute,
    double AverageExecutionMs,
    double P95ExecutionMs);

public record ServiceHealth(string Name, bool Online);

public interface IMetricsService
{
    Task<SystemMetrics> GetMetricsAsync(CancellationToken ct = default);
    Task<List<ServiceHealth>> GetHealthAsync(CancellationToken ct = default);
}

public interface IAuditLogService
{
    Task LogAsync(string actor, string action, string? details = null, CancellationToken ct = default);
}
