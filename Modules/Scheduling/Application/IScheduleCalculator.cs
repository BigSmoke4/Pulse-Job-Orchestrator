using Cronos;
using Pulse.Modules.Scheduling.Domain;

namespace Pulse.Modules.Scheduling.Application;

/// <summary>
/// Pure calculation of "when does this scheduled job run next" - kept
/// separate from persistence so it can be unit tested without a database.
/// </summary>
public interface IScheduleCalculator
{
    DateTime? ComputeNextRun(ScheduledJob job, DateTime fromUtc);
}

public class ScheduleCalculator : IScheduleCalculator
{
    public DateTime? ComputeNextRun(ScheduledJob job, DateTime fromUtc)
    {
        return job.ScheduleType switch
        {
            ScheduleType.Once => job.LastRunAtUtc is null ? job.RunAtUtc : null,
            ScheduleType.Daily => fromUtc.Date.AddDays(1).Add(TimeOfDayOrDefault(job)),
            ScheduleType.Weekly => fromUtc.Date.AddDays(7).Add(TimeOfDayOrDefault(job)),
            ScheduleType.Monthly => fromUtc.Date.AddMonths(1).Add(TimeOfDayOrDefault(job)),
            ScheduleType.Cron => ComputeCronNext(job, fromUtc),
            _ => null
        };
    }

    private static TimeSpan TimeOfDayOrDefault(ScheduledJob job) => job.RunAtUtc?.TimeOfDay ?? TimeSpan.Zero;

    private static DateTime? ComputeCronNext(ScheduledJob job, DateTime fromUtc)
    {
        if (string.IsNullOrWhiteSpace(job.CronExpression)) return null;
        var expr = CronExpression.Parse(job.CronExpression, CronFormat.Standard);
        return expr.GetNextOccurrence(fromUtc, TimeZoneInfo.Utc);
    }
}
