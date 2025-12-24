namespace Contracts.Orders;

public sealed record OrderCreatedPayload(
    Guid OrderId,
    long UserId,
    long Amount,
    string Description
);
