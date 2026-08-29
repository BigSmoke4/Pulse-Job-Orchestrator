using Pulse.Shared.Kernel;

namespace Pulse.Modules.Identity;

public class IdentityModule : IPulseModule
{
    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        // ASP.NET Core Identity itself is wired up in Program.cs because it
        // needs to run before the generic module loop (cookie auth,
        // PulseDbContext store). This registrar exists so IdentityModule
        // still participates in the same IPulseModule discovery pattern
        // as every other module, for consistency and future extension
        // (e.g. registering an IUserProvisioningService here later).
    }
}
