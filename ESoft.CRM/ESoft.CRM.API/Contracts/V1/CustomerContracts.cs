using System.ComponentModel.DataAnnotations;

namespace ESoft.CRM.API.Contracts.V1;

public sealed record RegisterCustomerRequest(
    [property: Required, StringLength(100)] string Name,
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: Required, StringLength(500)] string Address);

public sealed record CustomerResponse(
    Guid Id,
    string Name,
    string Email,
    string Address);
