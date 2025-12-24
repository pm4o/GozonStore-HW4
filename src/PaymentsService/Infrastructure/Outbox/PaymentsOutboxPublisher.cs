using Microsoft.EntityFrameworkCore;
using PaymentsService.Infrastructure.Persistence;
using PaymentsService.Messaging;

namespace PaymentsService.Infrastructure.Outbox;

public sealed class PaymentsOutboxPublisher : BackgroundService
{
    private readonly IDbContextFactory<PaymentsDbContext> _dbFactory;
    private readonly RabbitMqPublisher _publisher;

    public PaymentsOutboxPublisher(IDbContextFactory<PaymentsDbContext> dbFactory, RabbitMqPublisher publisher)
    {
        _dbFactory = dbFactory;
        _publisher = publisher;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatch(stoppingToken);
            }
            catch
            {
            }

            await Task.Delay(TimeSpan.FromMilliseconds(700), stoppingToken);
        }
    }

    private async Task PublishBatch(CancellationToken cancellationToken)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        var items = await db.OutboxMessages
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.OccurredAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (items.Count == 0)
            return;

        foreach (var item in items)
        {
            try
            {
                _publisher.PublishToPaymentsExchange(RabbitMqTopology.PaymentResultRoutingKey, item.Content, item.Id);
                item.ProcessedAt = DateTimeOffset.UtcNow;
                item.Error = null;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                item.Error = msg.Length > 1024 ? msg[..1024] : msg;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
