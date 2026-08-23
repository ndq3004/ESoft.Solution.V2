using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Esoft.Core.Security;

namespace ESoft.Orders.API.Checkout;

public interface ICustomerAddressResolver
{
    Task<string?> ResolveAsync(Guid addressId, bool shipping, CancellationToken cancellationToken);
}

public sealed class CustomerAddressResolver(HttpClient client, IHttpContextAccessor context, ICurrentPrincipal principal) : ICustomerAddressResolver
{
    public async Task<string?> ResolveAsync(Guid addressId, bool shipping, CancellationToken cancellationToken)
    {
        if (principal.CustomerId is null) return null;
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/v1/customers/me/addresses/{addressId}");
        if (context.HttpContext?.Request.Headers.Authorization.ToString() is { Length: > 0 } token)
            request.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        using var response = await client.SendAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden) return null;
        response.EnsureSuccessStatusCode();
        var address = await response.Content.ReadFromJsonAsync<CustomerAddressDto>(cancellationToken: cancellationToken);
        if (address is null || (shipping && !address.CanShip) || (!shipping && !address.CanBill)) return null;
        return $"{address.Recipient}, {address.Line1}, {address.City} {address.PostalCode}, {address.CountryCode}";
    }
    private sealed record CustomerAddressDto(string Recipient, string Line1, string City, string PostalCode, string CountryCode, bool CanShip, bool CanBill);
}
