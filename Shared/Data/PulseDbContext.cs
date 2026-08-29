using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Modules.QueueManagement.Domain;
using Pulse.Modules.WorkerManagement.Domain;
using Pulse.Modules.Scheduling.Domain;
using Pulse.Modules.Monitoring.Domain;
using Pulse.Modules.Identity.Domain;

namespace Pulse.Shared.Data;

/// <summary>
/// The single database context for the whole modular monolith. Each
/// module owns its own DbSet(s) and configures its own entities via
/// IEntityTypeConfiguration in that module's Infrastructure folder -
/// this class only aggregates them so there is exactly one schema/migration
/// history for the one deployable application and one database.
/// </summary>
public class PulseDbContext : IdentityDbContext<PulseUser, PulseRole, string>
{
    public PulseDbContext(DbContextOptions<PulseDbContext> options) : base(options) { }

    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobAttempt> JobAttempts => Set<JobAttempt>();

    public DbSet<Queue> Queues => Set<Queue>();

    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<WorkerHeartbeat> WorkerHeartbeats => Set<WorkerHeartbeat>();

    public DbSet<ScheduledJob> ScheduledJobs => Set<ScheduledJob>();

    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Job>(e =>
        {
            e.HasIndex(j => j.Status);
            e.HasIndex(j => j.QueueName);
            e.HasIndex(j => j.IdempotencyKey);
            e.HasIndex(j => new { j.QueueName, j.Priority, j.Status });
            e.Property(j => j.Type).HasMaxLength(200).IsRequired();
            e.Property(j => j.QueueName).HasMaxLength(100).IsRequired();
            e.HasMany(j => j.Attempts).WithOne().HasForeignKey(a => a.JobId);
        });

        builder.Entity<JobAttempt>(e =>
        {
            e.HasIndex(a => a.JobId);
        });

        builder.Entity<Queue>(e =>
        {
            e.HasIndex(q => q.Name).IsUnique();
        });

        builder.Entity<Worker>(e =>
        {
            e.HasIndex(w => w.Name).IsUnique();
            e.HasMany(w => w.Heartbeats).WithOne().HasForeignKey(h => h.WorkerId);
        });

        builder.Entity<ScheduledJob>(e =>
        {
            e.HasIndex(s => s.NextRunAtUtc);
        });

        builder.Entity<AuditLogEntry>(e =>
        {
            e.HasIndex(a => a.TimestampUtc);
        });

        builder.Entity<SystemSetting>(e =>
        {
            e.HasIndex(s => s.Key).IsUnique();
        });
    }
}
