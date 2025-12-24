using System.Text;
using System.Text.Json;
using Contracts.Envelope;
using Contracts.Payments;
using Microsoft.EntityFrameworkCore;
using OrdersService.Domain;
using OrdersService.Infrastructure.Persistence;
using OrdersService.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrdersService.Infrastructure.Consumers;

public sealed class PaymentResultConsumer : BackgroundService
{
    private readonly RabbitMqConsumerConnection _connection;
    private readonly RabbitMqTopology _topology;
    private readonly IDbContextFactory<OrdersDbContext> _dbFactory;

    public PaymentResultConsumer(RabbitMqConsumerConnection connection, RabbitMqTopology topology, IDbContextFactory<OrdersDbContext> dbFactory)
    {
        _connection = connection;
        _topology = topology;
        _dbFactory = dbFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var channel = _connection.CreateChannel();
        _topology.EnsureOrdersConsumerTopology(channel);
        channel.BasicQos(0, 50, false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (_, ea) => await HandleMessage(channel, ea, stoppingToken);

        channel.BasicConsume(queue: RabbitMqTopology.OrdersPaymentResultQueue, autoAck: false, consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
    }

    private async Task HandleMessage(IModel channel, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            var msg = JsonSerializer.Deserialize<IntegrationMessage<PaymentResultPayload>>(json);

            if (msg is null)
            {
                channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

            var exists = await db.InboxMessages.AnyAsync(x => x.Id == msg.MessageId, cancellationToken);
            if (exists)
            {
                channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            var now = DateTimeOffset.UtcNow;

            db.InboxMessages.Add(new InboxMessageEntity
            {
                Id = msg.MessageId,
                ReceivedAt = now
            });

            var newStatus = msg.Payload.Success ? OrderStatus.Finished : OrderStatus.Cancelled;

            var order = await db.Orders
                .SingleOrDefaultAsync(
                    o => o.Id == msg.Payload.OrderId
                         && o.UserId == msg.Payload.UserId
                         && o.Status == OrderStatus.New,
                    cancellationToken);

            if (order is not null)
            {
                order.Status = newStatus;
                order.UpdatedAt = now;
            }

            await db.SaveChangesAsync(cancellationToken);

            channel.BasicAck(ea.DeliveryTag, false);
        }
        catch
        {
            channel.BasicNack(ea.DeliveryTag, false, true);
        }
    }

}
