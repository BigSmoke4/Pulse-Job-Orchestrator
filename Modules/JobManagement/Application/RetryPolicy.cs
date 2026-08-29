namespace Pulse.Modules.JobManagement.Application;

/// <summary>
/// Pure, easily-unit-tested exponential backoff calculation.
/// Delays: 5s, 15s, 45s, 2m, 6m... (each step x3, first step 5s).
/// </summary>
public static class RetryPolicy
{
    public static TimeSpan GetDelay(int attemptNumber, TimeSpan? baseDelay = null)
    {
        if (attemptNumber < 1) attemptNumber = 1;
        var b = baseDelay ?? TimeSpan.FromSeconds(5);
        var seconds = b.TotalSeconds * Math.Pow(3, attemptNumber - 1);
        return TimeSpan.FromSeconds(seconds);
    }
}
