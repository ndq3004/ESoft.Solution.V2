namespace ESoft.Contracts.Shipping.V1.Commands;

public sealed record ShipOrder(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    string ShipToAddress);
