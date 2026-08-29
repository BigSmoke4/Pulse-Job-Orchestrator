using RabbitMQ.Client;

namespace Pulse.Shared.Infrastructure;

public class RabbitMqOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
}

/// <summary>
/// A single, resilient shared connection factory for RabbitMQ. Channels
/// are cheap and short-lived (one per publish/consume operation);
/// connections are expensive and long-lived - so we hold exactly one
/// connection per process and hand out channels from it.
/// </summary>
public interface IRabbitMqConnectionProvider
{
    IConnection GetConnection();
}

public class RabbitMqConnectionProvider : IRabbitMqConnectionProvider, IDisposable
{
    private readonly RabbitMqOptions _options;
    private IConnection? _connection;
    private readonly object _lock = new();

    public RabbitMqConnectionProvider(RabbitMqOptions options) => _options = options;

    public IConnection GetConnection()
    {
        lock (_lock)
        {
            if (_connection is { IsOpen: true }) return _connection;

            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
            };
            _connection = factory.CreateConnection("pulse-app");
            return _connection;
        }
    }

    public void Dispose() => _connection?.Dispose();
}
