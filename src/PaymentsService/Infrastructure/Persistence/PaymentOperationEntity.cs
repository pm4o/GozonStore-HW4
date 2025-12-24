using PaymentsService.Domain;

namespace PaymentsService.Infrastructure.Persistence;

public sealed class PaymentOperationEntity
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public long UserId { get; set; }
    public long Amount { get; set; }
    public PaymentOperationStatus Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
