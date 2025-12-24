namespace OrdersService.Infrastructure.Persistence;

public sealed class InboxMessageEntity
{
    public Guid Id { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
