namespace Pulse.Shared.Kernel;

/// <summary>
/// Marker interface implemented by each module's dependency-injection
/// registrar (e.g. JobManagementModule, QueueManagementModule). Program.cs
/// discovers and registers every module through this contract instead of
/// modules registering themselves in a shared Program.cs, which keeps
/// module boundaries explicit.
/// </summary>
public interface IPulseModule
{
    void RegisterServices(IServiceCollection services, IConfiguration configuration);
    void MapEndpoints(IEndpointRouteBuilder endpoints) { }
}
