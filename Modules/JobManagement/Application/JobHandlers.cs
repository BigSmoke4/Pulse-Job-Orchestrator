namespace Pulse.Modules.JobManagement.Application;

public class SendEmailJobHandler : IJobHandler
{
    public string JobType => "SendEmail";
    public async Task ExecuteAsync(string payloadJson, CancellationToken cancellationToken)
    {
        await Task.Delay(Random.Shared.Next(100, 400), cancellationToken);
    }
}

public class GenerateInvoiceJobHandler : IJobHandler
{
    public string JobType => "GenerateInvoice";
    public async Task ExecuteAsync(string payloadJson, CancellationToken cancellationToken)
    {
        await Task.Delay(Random.Shared.Next(200, 600), cancellationToken);
        if (Random.Shared.NextDouble() < 0.15)
            throw new InvalidOperationException("Database connection timeout");
    }
}

public class ProcessOrderJobHandler : IJobHandler
{
    public string JobType => "ProcessOrder";
    public async Task ExecuteAsync(string payloadJson, CancellationToken cancellationToken)
    {
        await Task.Delay(Random.Shared.Next(150, 500), cancellationToken);
    }
}

public class DatabaseBackupJobHandler : IJobHandler
{
    public string JobType => "DatabaseBackup";
    public async Task ExecuteAsync(string payloadJson, CancellationToken cancellationToken)
    {
        await Task.Delay(Random.Shared.Next(500, 1200), cancellationToken);
    }
}

public class ReportGenerationJobHandler : IJobHandler
{
    public string JobType => "ReportGeneration";
    public async Task ExecuteAsync(string payloadJson, CancellationToken cancellationToken)
    {
        await Task.Delay(Random.Shared.Next(300, 900), cancellationToken);
        if (Random.Shared.NextDouble() < 0.1)
            throw new InvalidOperationException("Report data source unavailable");
    }
}
