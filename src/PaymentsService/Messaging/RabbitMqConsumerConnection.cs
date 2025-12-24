using RabbitMQ.Client;

namespace PaymentsService.Messaging;

public sealed class RabbitMqConsumerConnection : IDisposable
{
    private readonly IConnection _connection;

    public RabbitMqConsumerConnection(RabbitMqConnectionFactory factory)
    {
        _connection = factory.Create();
    }

    public IModel CreateChannel()
    {
        return _connection.CreateModel();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
