using Pulse.Modules.JobManagement.Application;
using Pulse.Modules.JobManagement.Infrastructure;
using Pulse.Shared.Kernel;

namespace Pulse.Modules.JobManagement;

public class JobManagementModule : IPulseModule
{
    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IJobService, JobService>();
        services.AddScoped<IJobHandler, SendEmailJobHandler>();
        services.AddScoped<IJobHandler, GenerateInvoiceJobHandler>();
        services.AddScoped<IJobHandler, ProcessOrderJobHandler>();
        services.AddScoped<IJobHandler, DatabaseBackupJobHandler>();
        services.AddScoped<IJobHandler, ReportGenerationJobHandler>();
    }
}
