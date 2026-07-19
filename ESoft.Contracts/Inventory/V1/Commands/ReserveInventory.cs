using ESoft.Contracts.Common.V1;

namespace ESoft.Contracts.Inventory.V1.Commands;

public sealed record ReserveInventory(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    IReadOnlyCollection<OrderLine> Lines);
