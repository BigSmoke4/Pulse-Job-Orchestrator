using Pulse.Modules.JobManagement.Application;
using Xunit;

namespace Pulse.UnitTests;

public class RetryPolicyTests
{
    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 15)]
    [InlineData(3, 45)]
    [InlineData(4, 135)]
    public void GetDelay_FollowsExponentialBackoffSchedule(int attemptNumber, double expectedSeconds)
    {
        var delay = RetryPolicy.GetDelay(attemptNumber);
        Assert.Equal(expectedSeconds, delay.TotalSeconds, precision: 3);
    }

    [Fact]
    public void GetDelay_ClampsAttemptNumberBelowOne()
    {
        var delay = RetryPolicy.GetDelay(0);
        Assert.Equal(5, delay.TotalSeconds, precision: 3);
    }
}
