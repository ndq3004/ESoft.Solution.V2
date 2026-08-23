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

public sealed record ProfileResponse(Guid Id, string Name, string Email, long Version);
public sealed record UpdateProfileRequest([property: Required, StringLength(100)] string Name, [property: Required, EmailAddress, StringLength(254)] string Email);
public sealed record AddressRequest([property: Required, StringLength(80)] string Label, [property: Required, StringLength(160)] string Recipient, [property: Required, StringLength(250)] string Line1, [property: Required, StringLength(100)] string City, [property: Required, StringLength(20)] string PostalCode, [property: Required, StringLength(2, MinimumLength = 2)] string CountryCode, bool CanShip = true, bool CanBill = true);
public sealed record AddressResponse(Guid Id, string Label, string Recipient, string Line1, string City, string PostalCode, string CountryCode, bool CanShip, bool CanBill, bool IsDefaultShipping, bool IsDefaultBilling, long Version);
public sealed record PreferencesResponse(string Locale, bool MarketingEmailsEnabled, long Version);
public sealed record UpdatePreferencesRequest([property: Required, StringLength(16)] string Locale, bool MarketingEmailsEnabled);
