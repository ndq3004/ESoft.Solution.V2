using System.Net.Http.Headers;
using System.Net.Http.Json;
using ESoft.Orders.Application;

namespace ESoft.Orders.API.Checkout;

public sealed class HttpCheckoutCartProvider(HttpClient client, IHttpContextAccessor httpContextAccessor)
    : ICheckoutCartProvider
{
    public async Task<CheckoutCartSnapshot> GetAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/carts/me/checkout-snapshot");
        var authorization = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!AuthenticationHeaderValue.TryParse(authorization, out var header))
            throw new InvalidOperationException("An authenticated Cart request is required.");
        request.Headers.Authorization = header;

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var snapshot = await response.Content.ReadFromJsonAsync<CartSnapshotResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Cart returned an empty checkout snapshot.");
        if (snapshot.CustomerId != customerId)
            throw new InvalidOperationException("Cart returned a snapshot for a different customer.");
        return new CheckoutCartSnapshot(snapshot.CustomerId,
            snapshot.Items.Select(line => new CheckoutLineInput(line.ProductId, line.VariantId, line.Quantity)).ToArray(),
            snapshot.ValidatedAtUtc);
    }

    private sealed record CartSnapshotResponse(
        Guid CustomerId,
        IReadOnlyCollection<CartSnapshotLineResponse> Items,
        DateTimeOffset ValidatedAtUtc);

    private sealed record CartSnapshotLineResponse(Guid ProductId, Guid VariantId, int Quantity);
}
