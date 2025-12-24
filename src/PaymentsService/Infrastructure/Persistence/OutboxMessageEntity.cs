namespace PaymentsService.Infrastructure.Persistence;

public sealed class OutboxMessageEntity
{
    public Guid Id { get; set; }
    public string MessageType { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? Error { get; set; }
}
