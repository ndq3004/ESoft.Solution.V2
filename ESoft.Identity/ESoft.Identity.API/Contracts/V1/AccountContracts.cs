namespace ESoft.Identity.API.Contracts.V1;

public sealed record AccountResponse(
    Guid Id,
    string Email,
    string DisplayName);
