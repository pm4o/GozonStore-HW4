namespace Contracts.Payments;

public sealed record PaymentResultPayload(
    Guid OrderId,
    long UserId,
    bool Success,
    string? FailureReason
);
