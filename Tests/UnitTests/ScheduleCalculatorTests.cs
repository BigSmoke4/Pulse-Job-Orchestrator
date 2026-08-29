using Pulse.Modules.Scheduling.Application;
using Pulse.Modules.Scheduling.Domain;
using Xunit;

namespace Pulse.UnitTests;

public class ScheduleCalculatorTests
{
    private readonly IScheduleCalculator _calculator = new ScheduleCalculator();

    [Fact]
    public void Daily_ComputesNextRunOneDayAhead()
    {
        var job = new ScheduledJob { ScheduleType = ScheduleType.Daily, RunAtUtc = new DateTime(2026, 1, 1, 2, 0, 0, DateTimeKind.Utc) };
        var from = new DateTime(2026, 1, 5, 10, 0, 0, DateTimeKind.Utc);

        var next = _calculator.ComputeNextRun(job, from);

        Assert.Equal(new DateTime(2026, 1, 6, 2, 0, 0), next);
    }

    [Fact]
    public void Once_ReturnsNull_AfterItHasAlreadyRun()
    {
        var job = new ScheduledJob { ScheduleType = ScheduleType.Once, RunAtUtc = DateTime.UtcNow, LastRunAtUtc = DateTime.UtcNow };
        var next = _calculator.ComputeNextRun(job, DateTime.UtcNow);
        Assert.Null(next);
    }

    [Fact]
    public void Cron_ComputesNextOccurrence()
    {
        var job = new ScheduledJob { ScheduleType = ScheduleType.Cron, CronExpression = "0 2 * * *" };
        var from = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        var next = _calculator.ComputeNextRun(job, from);

        Assert.NotNull(next);
        Assert.Equal(2, next!.Value.Hour);
    }
}
