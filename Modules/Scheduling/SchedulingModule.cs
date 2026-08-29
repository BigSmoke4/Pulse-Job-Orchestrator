using Pulse.Modules.Scheduling.Application;
using Pulse.Modules.Scheduling.Infrastructure;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.Scheduling;

public class SchedulingModule : IPulseModule
{
    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IScheduleCalculator, ScheduleCalculator>();
        services.AddHostedService<SchedulerHostedService>();
    }
}
