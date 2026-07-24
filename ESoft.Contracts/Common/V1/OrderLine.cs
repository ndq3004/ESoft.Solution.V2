namespace ESoft.Contracts.Common.V1;

public sealed record OrderLine(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice,
    Guid? VariantId = null,
    string? Sku = null,
    string? DisplayName = null,
    string Currency = "USD",
    decimal Discount = 0,
    decimal Tax = 0);
