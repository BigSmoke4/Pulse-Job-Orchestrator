using Pulse.Modules.QueueManagement.Application;
using Pulse.Modules.QueueManagement.Infrastructure;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.QueueManagement;

public class QueueManagementModule : IPulseModule
{
    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IQueueService, QueueService>();
    }
}
