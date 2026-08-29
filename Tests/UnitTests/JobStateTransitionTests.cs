using Pulse.Modules.JobManagement.Domain;
using Xunit;

namespace Pulse.UnitTests;

public class JobStateTransitionTests
{
    [Fact]
    public void NewJob_StartsInPendingState()
    {
        var job = Job.Create("SendEmail", "{}", JobPriority.Normal, "DEFAULT", null, 5);
        Assert.Equal(JobStatus.Pending, job.Status);
    }

    [Fact]
    public void MarkProcessing_IncrementsAttemptCountAndSetsWorker()
    {
        var job = Job.Create("SendEmail", "{}", JobPriority.Normal, "DEFAULT", null, 5);
        job.MarkProcessing("WORKER-01");

        Assert.Equal(JobStatus.Processing, job.Status);
        Assert.Equal(1, job.AttemptCount);
        Assert.Equal("WORKER-01", job.WorkerId);
    }

    [Fact]
    public void MarkFailed_TransitionsToRetrying_WhenAttemptsRemain()
    {
        var job = Job.Create("SendEmail", "{}", JobPriority.Normal, "DEFAULT", null, maxAttempts: 3);
        job.MarkProcessing("WORKER-01");
        job.MarkFailed("boom");

        Assert.Equal(JobStatus.Retrying, job.Status);
        Assert.True(job.CanRetry);
    }

    [Fact]
    public void MarkFailed_TransitionsToDeadLettered_WhenAttemptsExhausted()
    {
        var job = Job.Create("SendEmail", "{}", JobPriority.Normal, "DEFAULT", null, maxAttempts: 1);
        job.MarkProcessing("WORKER-01");
        job.MarkFailed("boom");

        Assert.Equal(JobStatus.DeadLettered, job.Status);
        Assert.False(job.CanRetry);
    }

    [Fact]
    public void MarkCompleted_ClearsLastError()
    {
        var job = Job.Create("SendEmail", "{}", JobPriority.Normal, "DEFAULT", null, 5);
        job.MarkProcessing("WORKER-01");
        job.MarkFailed("boom");
        job.MarkProcessing("WORKER-01");
        job.MarkCompleted();

        Assert.Equal(JobStatus.Completed, job.Status);
        Assert.Null(job.LastError);
    }
}
