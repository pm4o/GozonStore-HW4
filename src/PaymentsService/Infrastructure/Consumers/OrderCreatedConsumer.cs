using System.Text;
using System.Text.Json;
using Contracts.Envelope;
using Contracts.Orders;
using Contracts.Payments;
using Microsoft.EntityFrameworkCore;
using PaymentsService.Domain;
using PaymentsService.Infrastructure.Persistence;
using PaymentsService.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PaymentsService.Infrastructure.Consumers;

public sealed class OrderCreatedConsumer : BackgroundService
{
    private readonly RabbitMqConsumerConnection _connection;
    private readonly RabbitMqTopology _topology;
    private readonly IDbContextFactory<PaymentsDbContext> _dbFactory;

    public OrderCreatedConsumer(RabbitMqConsumerConnection connection, RabbitMqTopology topology, IDbContextFactory<PaymentsDbContext> dbFactory)
    {
        _connection = connection;
        _topology = topology;
        _dbFactory = dbFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var channel = _connection.CreateChannel();
        _topology.EnsurePaymentsConsumerTopology(channel);
        channel.BasicQos(0, 50, false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (_, ea) => await HandleMessage(channel, ea, stoppingToken);

        channel.BasicConsume(queue: RabbitMqTopology.PaymentsOrderCreatedQueue, autoAck: false, consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
    }

    private async Task HandleMessage(IModel channel, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            var msg = JsonSerializer.Deserialize<IntegrationMessage<OrderCreatedPayload>>(json);

            if (msg is null)
            {
                channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

            db.InboxMessages.Add(new InboxMessageEntity { Id = msg.MessageId, ReceivedAt = DateTimeOffset.UtcNow });

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                await tx.CommitAsync(cancellationToken);
                channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            var now = DateTimeOffset.UtcNow;

            var op = new PaymentOperationEntity
            {
                Id = Guid.NewGuid(),
                OrderId = msg.Payload.OrderId,
                UserId = msg.Payload.UserId,
                Amount = msg.Payload.Amount,
                Status = PaymentOperationStatus.Started,
                FailureReason = null,
                CreatedAt = now,
                UpdatedAt = now
            };

            db.PaymentOperations.Add(op);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                await tx.CommitAsync(cancellationToken);
                channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            var accountExists = await db.Accounts.AnyAsync(x => x.UserId == msg.Payload.UserId, cancellationToken);

            if (!accountExists)
            {
                op.Status = PaymentOperationStatus.Failed;
                op.FailureReason = PaymentFailureReason.AccountNotFound;
                op.UpdatedAt = now;

                var result = new IntegrationMessage<PaymentResultPayload>(
                    MessageId: Guid.NewGuid(),
                    MessageType: "PaymentResult",
                    OccurredAt: now,
                    Payload: new PaymentResultPayload(msg.Payload.OrderId, msg.Payload.UserId, false, PaymentFailureReason.AccountNotFound)
                );

                db.OutboxMessages.Add(new OutboxMessageEntity
                {
                    Id = result.MessageId,
                    MessageType = result.MessageType,
                    Content = JsonSerializer.Serialize(result),
                    OccurredAt = result.OccurredAt
                });

                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            var updated = await db.Accounts
                .Where(a => a.UserId == msg.Payload.UserId && a.Balance >= msg.Payload.Amount)
                .ExecuteUpdateAsync(updates => updates
                        .SetProperty(a => a.Balance, a => a.Balance - msg.Payload.Amount)
                        .SetProperty(a => a.UpdatedAt, _ => now),
                    cancellationToken);

            if (updated == 0)
            {
                op.Status = PaymentOperationStatus.Failed;
                op.FailureReason = PaymentFailureReason.InsufficientFunds;
                op.UpdatedAt = now;

                var result = new IntegrationMessage<PaymentResultPayload>(
                    MessageId: Guid.NewGuid(),
                    MessageType: "PaymentResult",
                    OccurredAt: now,
                    Payload: new PaymentResultPayload(msg.Payload.OrderId, msg.Payload.UserId, false, PaymentFailureReason.InsufficientFunds)
                );

                db.OutboxMessages.Add(new OutboxMessageEntity
                {
                    Id = result.MessageId,
                    MessageType = result.MessageType,
                    Content = JsonSerializer.Serialize(result),
                    OccurredAt = result.OccurredAt
                });

                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            op.Status = PaymentOperationStatus.Succeeded;
            op.FailureReason = null;
            op.UpdatedAt = now;

            var success = new IntegrationMessage<PaymentResultPayload>(
                MessageId: Guid.NewGuid(),
                MessageType: "PaymentResult",
                OccurredAt: now,
                Payload: new PaymentResultPayload(msg.Payload.OrderId, msg.Payload.UserId, true, null)
            );

            db.OutboxMessages.Add(new OutboxMessageEntity
            {
                Id = success.MessageId,
                MessageType = success.MessageType,
                Content = JsonSerializer.Serialize(success),
                OccurredAt = success.OccurredAt
            });

            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            channel.BasicAck(ea.DeliveryTag, false);
        }
        catch
        {
            channel.BasicNack(ea.DeliveryTag, false, true);
        }
    }
}
