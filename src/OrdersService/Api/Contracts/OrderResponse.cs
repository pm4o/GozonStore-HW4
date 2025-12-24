using OrdersService.Domain;

namespace OrdersService.Api.Contracts;

public sealed record OrderResponse(
    Guid Id,
    long UserId,
    long Amount,
    string Description,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);
