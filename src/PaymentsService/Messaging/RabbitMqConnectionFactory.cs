using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace PaymentsService.Messaging;

public sealed class RabbitMqConnectionFactory
{
    private readonly RabbitMqOptions _options;

    public RabbitMqConnectionFactory(RabbitMqOptions options)
    {
        _options = options;
    }

    public IConnection Create()
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.User,
            Password = _options.Password,
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true
        };

        const int maxAttempts = 10;
        var delay = TimeSpan.FromSeconds(3);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return factory.CreateConnection();
            }
            catch (BrokerUnreachableException) when (attempt < maxAttempts)
            {
                Thread.Sleep(delay);
            }
        }

        return factory.CreateConnection();
    }
}
