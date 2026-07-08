namespace ESoft.Contracts;

public sealed record OrderLine(Guid ProductId, int Quantity, decimal UnitPrice);

public sealed record OrderSubmitted(
    Guid OrderId,
    Guid CustomerId,
    string ShipToAddress,
    IReadOnlyCollection<OrderLine> Lines,
    decimal TotalAmount);

public sealed record ReserveInventory(Guid OrderId, IReadOnlyCollection<OrderLine> Lines);

public sealed record InventoryReserved(Guid OrderId);

public sealed record InventoryReservationFailed(Guid OrderId, string Reason);

public sealed record ReleaseInventory(Guid OrderId);

public sealed record InventoryReleased(Guid OrderId);

public sealed record ChargePayment(Guid OrderId, Guid CustomerId, decimal Amount);

public sealed record PaymentCharged(Guid OrderId, Guid PaymentId);

public sealed record PaymentFailed(Guid OrderId, string Reason);

public sealed record RefundPayment(Guid OrderId, Guid PaymentId, decimal Amount);

public sealed record PaymentRefunded(Guid OrderId, Guid PaymentId);

public sealed record ShipOrder(Guid OrderId, string ShipToAddress);

public sealed record ShipmentCompleted(Guid OrderId, Guid ShipmentId);

public sealed record ShipmentFailed(Guid OrderId, string Reason);

public sealed record SendOrderNotification(Guid OrderId, string Message);

public sealed record NotificationSent(Guid OrderId);

public sealed record CancelOrder(Guid OrderId, string Reason);

public sealed record OrderCancelled(Guid OrderId);
