using Microsoft.EntityFrameworkCore;
using Pulse.Modules.JobManagement.Application;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Modules.Scheduling.Application;
using Pulse.Modules.WorkerManagement.Application;
using Pulse.Shared.Data;

namespace Pulse.Modules.Scheduling.Infrastructure;

/// <summary>
/// Polls ScheduledJobs once a minute and submits a new Job through
/// IJobService whenever NextRunAtUtc has passed, then recomputes the
/// following run. Also periodically sweeps for offline workers -
/// keeping both time-based concerns in one lightweight hosted service.
/// </summary>
public class SchedulerHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SchedulerHostedService> _logger;

    public SchedulerHostedService(IServiceProvider serviceProvider, ILogger<SchedulerHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<PulseDbContext>();
                var jobService = scope.ServiceProvider.GetRequiredService<IJobService>();
                var calculator = scope.ServiceProvider.GetRequiredService<IScheduleCalculator>();
                var workerService = scope.ServiceProvider.GetRequiredService<IWorkerService>();

                var due = await db.ScheduledJobs
                    .Where(s => s.Enabled && s.NextRunAtUtc != null && s.NextRunAtUtc <= DateTime.UtcNow)
                    .ToListAsync(stoppingToken);

                foreach (var scheduled in due)
                {
                    await jobService.SubmitAsync(scheduled.JobType, scheduled.PayloadJson, JobPriority.Normal, "DEFAULT", null, 5, stoppingToken);
                    scheduled.LastRunAtUtc = DateTime.UtcNow;
                    scheduled.NextRunAtUtc = calculator.ComputeNextRun(scheduled, DateTime.UtcNow);
                }

                foreach (var scheduled in await db.ScheduledJobs.Where(s => s.Enabled && s.NextRunAtUtc == null).ToListAsync(stoppingToken))
                    scheduled.NextRunAtUtc = calculator.ComputeNextRun(scheduled, DateTime.UtcNow);

                if (due.Count > 0)
                    await db.SaveChangesAsync(stoppingToken);

                await workerService.DetectOfflineWorkersAsync(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scheduler tick failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
