namespace Contracts.Envelope;

public sealed record IntegrationMessage<TPayload>(
    Guid MessageId,
    string MessageType,
    DateTimeOffset OccurredAt,
    TPayload Payload
);
