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
public sealed record PreferencesResponse(string Locale, bool MarketingEmailsEnabled, long Version, bool WishlistPriceDropEmailsEnabled = false, bool WishlistBackInStockEmailsEnabled = false);
public sealed record UpdatePreferencesRequest([property: Required, StringLength(16)] string Locale, bool MarketingEmailsEnabled, bool WishlistPriceDropEmailsEnabled = false, bool WishlistBackInStockEmailsEnabled = false);

public sealed record CreateWishlistRequest([property: Required, StringLength(80)] string Name);

public sealed record RenameWishlistRequest([property: Required, StringLength(80)] string Name);
public sealed record UpsertWishlistItemRequest(Guid ProductId, [property: Range(1, 99)] int DesiredQuantity = 1, bool PriceDropAlertEnabled = false, bool BackInStockAlertEnabled = false);
public sealed record WishlistSummaryResponse(Guid Id, string Name, bool IsDefault, int ItemCount, long Version);
public sealed record WishlistItemResponse(
    Guid Id,
    Guid ProductId,
    Guid VariantId,
    int DesiredQuantity,
    bool PriceDropAlertEnabled,
    bool BackInStockAlertEnabled,
    DateTimeOffset SavedAtUtc,
    long Version,
    string CatalogStatus,
    string? ProductName = null,
    string? Sku = null,
    decimal? CurrentUnitPrice = null,
    string? Currency = null,
    Guid? PriceVersion = null,
    string? Availability = null,
    DateTimeOffset? AvailabilityAsOfUtc = null,
    bool? IsSellable = null,
    DateTimeOffset? CatalogCalculatedAtUtc = null);
public sealed record WishlistResponse(Guid Id, string Name, bool IsDefault, IReadOnlyCollection<WishlistItemResponse> Items, long Version);
public sealed record MoveWishlistItemToCartResponse(Guid WishlistId, Guid WishlistItemId, Guid ProductId,
    Guid VariantId, int Quantity, string ProductName, string Sku, decimal UnitPrice, string Currency,
    Guid PriceVersion, DateTimeOffset QuotedAtUtc, decimal CartSubtotal, DateTimeOffset CompletedAtUtc);
