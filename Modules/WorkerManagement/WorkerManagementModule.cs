using Pulse.Modules.WorkerManagement.Application;
using Pulse.Modules.WorkerManagement.Infrastructure;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.WorkerManagement;

public class WorkerManagementModule : IPulseModule
{
    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IWorkerService, WorkerService>();

        var workerCount = configuration.GetValue<int>("Pulse:SimulatedWorkerCount", 4);
        for (var i = 1; i <= workerCount; i++)
        {
            var name = $"WORKER-{i:D2}";
            services.AddSingleton<IHostedService>(sp => new JobConsumerHostedService(
                sp,
                sp.GetRequiredService<Pulse.Shared.Infrastructure.IRabbitMqConnectionProvider>(),
                sp.GetRequiredService<ILogger<JobConsumerHostedService>>(),
                name));
        }
    }
}
