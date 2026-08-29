namespace Pulse.Modules.JobManagement.Application;

/// <summary>
/// Contract implemented by every job type. Adding a new kind of job means
/// adding a new IJobHandler implementation and registering it in DI -
/// never editing a central switch statement.
/// </summary>
public interface IJobHandler
{
    string JobType { get; }
    Task ExecuteAsync(string payloadJson, CancellationToken cancellationToken);
}
