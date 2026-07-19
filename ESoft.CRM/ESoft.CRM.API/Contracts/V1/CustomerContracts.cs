namespace ESoft.CRM.API.Contracts.V1;

public sealed record RegisterCustomerRequest(
    string Name,
    string Email,
    string Address);

public sealed record CustomerResponse(
    Guid Id,
    string Name,
    string Email,
    string Address);
