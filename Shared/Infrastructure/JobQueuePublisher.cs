using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace Pulse.Shared.Infrastructure;

public record JobQueueMessage(int JobId, string JobType, string PayloadJson, string QueueName, int Priority);

/// <summary>
/// Publishes job-ready messages onto RabbitMQ. Each Pulse queue name maps
/// 1:1 onto a durable RabbitMQ queue, with a matching dead-letter exchange
/// so messages that exhaust retries land in PULSE.DEADLETTER automatically
/// at the broker level (in addition to the DeadLettered status we track
/// in SQL for the UI).
/// </summary>
public interface IJobQueuePublisher
{
    void Publish(JobQueueMessage message);
}

public class RabbitMqJobQueuePublisher : IJobQueuePublisher
{
    private readonly IRabbitMqConnectionProvider _connectionProvider;
    public const string DeadLetterExchange = "pulse.dlx";

    public RabbitMqJobQueuePublisher(IRabbitMqConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public void Publish(JobQueueMessage message)
    {
        using var channel = _connectionProvider.GetConnection().CreateModel();
        DeclareTopology(channel, message.QueueName);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var props = channel.CreateBasicProperties();
        props.Persistent = true;
        props.Priority = (byte)Math.Clamp(message.Priority, 0, 9);

        channel.BasicPublish(exchange: "", routingKey: QueueNameFor(message.QueueName), basicProperties: props, body: body);
    }

    public static string QueueNameFor(string logicalQueueName) => $"pulse.queue.{logicalQueueName.ToLowerInvariant()}";

    public static void DeclareTopology(IModel channel, string logicalQueueName)
    {
        channel.ExchangeDeclare(DeadLetterExchange, ExchangeType.Fanout, durable: true);
        var dlq = $"pulse.deadletter.{logicalQueueName.ToLowerInvariant()}";
        channel.QueueDeclare(dlq, durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind(dlq, DeadLetterExchange, routingKey: "");

        var args = new Dictionary<string, object>
        {
            { "x-max-priority", 10 },
            { "x-dead-letter-exchange", DeadLetterExchange }
        };
        channel.QueueDeclare(QueueNameFor(logicalQueueName), durable: true, exclusive: false, autoDelete: false, arguments: args);
    }
}
