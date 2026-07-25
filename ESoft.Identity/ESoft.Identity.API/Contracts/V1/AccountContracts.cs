namespace ESoft.Identity.API.Contracts.V1;

public sealed record AccountResponse(
    Guid InternalPrincipalId,
    Guid? CustomerId,
    string? Email,
    string? DisplayName);
