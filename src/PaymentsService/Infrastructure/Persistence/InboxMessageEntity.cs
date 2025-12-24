namespace PaymentsService.Infrastructure.Persistence;

public sealed class InboxMessageEntity
{
    public Guid Id { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
