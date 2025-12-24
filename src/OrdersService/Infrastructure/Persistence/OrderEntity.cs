using OrdersService.Domain;

namespace OrdersService.Infrastructure.Persistence;

public sealed class OrderEntity
{
    public Guid Id { get; set; }
    public long UserId { get; set; }
    public long Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
