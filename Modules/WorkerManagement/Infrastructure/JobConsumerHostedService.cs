using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pulse.Modules.JobManagement.Application;
using Pulse.Modules.JobManagement.Domain;
using Pulse.Modules.WorkerManagement.Application;
using Pulse.Shared.Data;
using Pulse.Shared.Infrastructure;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Pulse.Modules.WorkerManagement.Infrastructure;

/// <summary>
/// Simulates a fleet of worker processes inside the single Pulse deployable.
/// In a real deployment these would run as separate worker containers -
/// here they are BackgroundServices so the whole system is demonstrable
/// with a single `docker compose up`. Each instance connects to RabbitMQ,
/// consumes from every known Pulse queue, resolves the right IJobHandler,
/// executes it, and reports success/failure back through JobManagement.
/// </summary>
public class JobConsumerHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IRabbitMqConnectionProvider _connectionProvider;
    private readonly string _workerName;
    private readonly ILogger<JobConsumerHostedService> _logger;
    private static readonly string[] KnownQueues = { "DEFAULT", "HIGH_PRIORITY", "LOW_PRIORITY", "REPORTS" };

    public JobConsumerHostedService(
        IServiceProvider serviceProvider,
        IRabbitMqConnectionProvider connectionProvider,
        ILogger<JobConsumerHostedService> logger,
        string workerName)
    {
        _serviceProvider = serviceProvider;
        _connectionProvider = connectionProvider;
        _logger = logger;
        _workerName = workerName;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var workerService = scope.ServiceProvider.GetRequiredService<IWorkerService>();
        await workerService.RegisterOrUpdateAsync(_workerName, stoppingToken);

        IModel? channel = null;
        try
        {
            channel = _connectionProvider.GetConnection().CreateModel();
            channel.BasicQos(0, 1, false);

            foreach (var q in KnownQueues)
                RabbitMqJobQueuePublisher.DeclareTopology(channel, q);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, ea) => await HandleMessageAsync(ea, channel!, stoppingToken);

            foreach (var q in KnownQueues)
                channel.BasicConsume(RabbitMqJobQueuePublisher.QueueNameFor(q), autoAck: false, consumer: consumer);

            _logger.LogInformation("Worker {Worker} connected to RabbitMQ and consuming {Queues}", _workerName, string.Join(",", KnownQueues));

            while (!stoppingToken.IsCancellationRequested)
            {
                await SendHeartbeatAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Worker {Worker} could not connect to RabbitMQ - it will retry when the host restarts the service", _workerName);
        }
        finally
        {
            channel?.Dispose();
        }
    }

    private async Task SendHeartbeatAsync(CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var workerService = scope.ServiceProvider.GetRequiredService<IWorkerService>();
        var heartbeatCache = scope.ServiceProvider.GetRequiredService<IWorkerHeartbeatCache>();

        var cpu = Random.Shared.Next(15, 75);
        var memory = Random.Shared.Next(30, 80);
        await workerService.RecordHeartbeatAsync(_workerName, cpu, memory, ct);
        await heartbeatCache.SetAsync(_workerName, DateTime.UtcNow, TimeSpan.FromSeconds(30));
    }

    private async Task HandleMessageAsync(BasicDeliverEventArgs ea, IModel channel, CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PulseDbContext>();
        var handlers = scope.ServiceProvider.GetServices<IJobHandler>().ToDictionary(h => h.JobType);
        var workerService = scope.ServiceProvider.GetRequiredService<IWorkerService>();
        var lockService = scope.ServiceProvider.GetRequiredService<IDistributedLockService>();
        var idempotency = scope.ServiceProvider.GetRequiredService<IIdempotencyService>();
        var publisher = scope.ServiceProvider.GetRequiredService<IJobQueuePublisher>();

        var body = Encoding.UTF8.GetString(ea.Body.ToArray());
        var message = JsonSerializer.Deserialize<JobQueueMessage>(body);
        if (message is null) { channel.BasicAck(ea.DeliveryTag, false); return; }

        var job = await db.Jobs.FindAsync(new object?[] { message.JobId }, stoppingToken);
        if (job is null || job.Status == JobStatus.Cancelled)
        {
            channel.BasicAck(ea.DeliveryTag, false);
            return;
        }

        // Idempotency: skip work already completed under this key.
        if (!string.IsNullOrWhiteSpace(job.IdempotencyKey) &&
            await idempotency.HasBeenProcessedAsync(job.IdempotencyKey) &&
            job.Status == JobStatus.Completed)
        {
            channel.BasicAck(ea.DeliveryTag, false);
            return;
        }

        // Distributed lock: prevent two workers from executing the same job concurrently.
        await using var jobLock = await lockService.TryAcquireAsync($"job:{job.Id}", TimeSpan.FromMinutes(2));
        if (jobLock is null)
        {
            channel.BasicNack(ea.DeliveryTag, false, requeue: true);
            return;
        }

        job.MarkProcessing(_workerName);
        var attempt = new Pulse.Modules.JobManagement.Domain.JobAttempt
        {
            JobId = job.Id,
            AttemptNumber = job.AttemptCount,
            WorkerId = _workerName,
            StartedAtUtc = DateTime.UtcNow
        };
        db.JobAttempts.Add(attempt);
        await db.SaveChangesAsync(stoppingToken);

        try
        {
            if (!handlers.TryGetValue(job.Type, out var handler))
                throw new InvalidOperationException($"No IJobHandler registered for job type '{job.Type}'");

            await handler.ExecuteAsync(job.PayloadJson, stoppingToken);

            job.MarkCompleted();
            attempt.Succeeded = true;
            attempt.FinishedAtUtc = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(job.IdempotencyKey))
                await idempotency.TryMarkProcessedAsync(job.IdempotencyKey, TimeSpan.FromHours(24));

            await workerService.MarkJobProcessedAsync(_workerName, stoppingToken);
            await db.SaveChangesAsync(stoppingToken);
            channel.BasicAck(ea.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            job.MarkFailed(ex.Message);
            attempt.Succeeded = false;
            attempt.Error = ex.Message;
            attempt.FinishedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(stoppingToken);

            channel.BasicAck(ea.DeliveryTag, false);

            if (job.Status == JobStatus.Retrying)
            {
                var delay = RetryPolicy.GetDelay(job.AttemptCount);
                _ = Task.Run(async () =>
                {
                    await Task.Delay(delay, CancellationToken.None);
                    publisher.Publish(new JobQueueMessage(job.Id, job.Type, job.PayloadJson, job.QueueName, (int)job.Priority));
                }, CancellationToken.None);
            }
        }
    }
}
