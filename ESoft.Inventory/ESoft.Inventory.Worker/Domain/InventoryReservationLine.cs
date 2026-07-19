namespace ESoft.Inventory.Worker.Domain;

public sealed record InventoryReservationLine(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);
