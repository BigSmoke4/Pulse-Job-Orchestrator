using Microsoft.EntityFrameworkCore;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Modules.JobManagement.Infrastructure;
using Pulse.Shared.Data;
using Pulse.Shared.Infrastructure;
using Xunit;

namespace Pulse.IntegrationTests;

/// <summary>
/// Exercises JobService against a real (in-memory SQLite) database to
/// verify idempotency behaviour end-to-end. RabbitMQ publishing is
/// swapped for a no-op fake so this test suite runs without a broker -
/// true RabbitMQ/Redis integration tests are marked [Trait("Category","RequiresInfra")]
/// and are intended to run in CI against the docker-compose stack.
/// </summary>
public class JobServiceIntegrationTests : IDisposable
{
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly PulseDbContext _db;
    private readonly JobService _sut;

    private class NoOpPublisher : IJobQueuePublisher
    {
        public void Publish(JobQueueMessage message) { }
    }

    private class AlwaysFreshIdempotencyService : IIdempotencyService
    {
        public Task<bool> TryMarkProcessedAsync(string key, TimeSpan retention) => Task.FromResult(true);
        public Task<bool> HasBeenProcessedAsync(string key) => Task.FromResult(false);
    }

    public JobServiceIntegrationTests()
    {
        _connection = new Microsoft.Data.Sqlite.SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<PulseDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new PulseDbContext(options);
        _db.Database.EnsureCreated();

        _sut = new JobService(_db, new NoOpPublisher(), new AlwaysFreshIdempotencyService());
    }

    [Fact]
    public async Task SubmitAsync_WithDuplicateIdempotencyKey_ReturnsOriginalJob()
    {
        var first = await _sut.SubmitAsync("SendEmail", "{}", JobPriority.Normal, "DEFAULT", "ORDER-1", 5);
        var second = await _sut.SubmitAsync("SendEmail", "{}", JobPriority.Normal, "DEFAULT", "ORDER-1", 5);

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.Equal(first.Value!.Id, second.Value!.Id);

        var count = await _db.Jobs.CountAsync(j => j.IdempotencyKey == "ORDER-1");
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task SubmitAsync_PersistsJobAsQueued()
    {
        var result = await _sut.SubmitAsync("ProcessOrder", "{}", JobPriority.High, "HIGH_PRIORITY", null, 5);

        var stored = await _db.Jobs.FindAsync(result.Value!.Id);
        Assert.NotNull(stored);
        Assert.Equal(JobStatus.Queued, stored!.Status);
    }

    [Fact]
    public async Task CancelAsync_MarksJobCancelled()
    {
        var submitted = await _sut.SubmitAsync("SendEmail", "{}", JobPriority.Low, "DEFAULT", null, 5);

        var result = await _sut.CancelAsync(submitted.Value!.Id);

        Assert.True(result.Succeeded);
        var stored = await _db.Jobs.FindAsync(submitted.Value!.Id);
        Assert.Equal(JobStatus.Cancelled, stored!.Status);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
