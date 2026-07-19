namespace ESoft.Contracts.Common.V1;

public sealed record OrderLine(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);
