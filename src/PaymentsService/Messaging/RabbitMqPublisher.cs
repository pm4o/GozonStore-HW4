using System.Text;
using RabbitMQ.Client;

namespace PaymentsService.Messaging;

public sealed class RabbitMqPublisher : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly RabbitMqTopology _topology;

    public RabbitMqPublisher(RabbitMqConnectionFactory factory, RabbitMqTopology topology)
    {
        _topology = topology;
        _connection = factory.Create();
        _channel = _connection.CreateModel();
        _topology.EnsurePaymentsPublisherTopology(_channel);
        _topology.EnsurePaymentsConsumerTopology(_channel);
    }

    public void PublishToPaymentsExchange(string routingKey, string body, Guid messageId)
    {
        var props = _channel.CreateBasicProperties();
        props.DeliveryMode = 2;
        props.MessageId = messageId.ToString();
        props.ContentType = "application/json";
        props.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        var bytes = Encoding.UTF8.GetBytes(body);
        _channel.BasicPublish(exchange: RabbitMqTopology.PaymentsExchange, routingKey: routingKey, basicProperties: props, body: bytes);
    }

    public void Dispose()
    {
        _channel.Dispose();
        _connection.Dispose();
    }
}
