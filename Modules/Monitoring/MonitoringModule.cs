using Pulse.Modules.Monitoring.Application;
using Pulse.Modules.Monitoring.Infrastructure;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.Monitoring;

public class MonitoringModule : IPulseModule
{
    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IMetricsService, MetricsService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
    }
}
