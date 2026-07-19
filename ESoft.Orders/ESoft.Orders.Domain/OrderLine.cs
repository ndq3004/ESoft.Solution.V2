namespace ESoft.Orders.Domain;

public sealed record OrderLine(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);
