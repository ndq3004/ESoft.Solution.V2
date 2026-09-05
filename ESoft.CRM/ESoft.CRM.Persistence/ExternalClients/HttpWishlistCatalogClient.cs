using System.Net;
using System.Net.Http.Json;
using ESoft.CRM.Application.Wishlists;

namespace ESoft.CRM.Infrastructure.ExternalClients;

public sealed class HttpWishlistCatalogClient(HttpClient httpClient) : IWishlistCatalogClient
{
    public async Task<IReadOnlyDictionary<Guid, WishlistVariantSnapshot>> GetVariantSnapshotsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken)
    {
        var requested = variantIds.Where(x => x != Guid.Empty).Distinct().ToArray();
        if (requested.Length == 0) return new Dictionary<Guid, WishlistVariantSnapshot>();
        if (requested.Length > 200) throw new ArgumentOutOfRangeException(nameof(variantIds), "At most 200 variants can be requested.");

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                using var response = await httpClient.PostAsJsonAsync(
                    "api/v2/products/variant-snapshots",
                    new VariantSnapshotBatchRequest(requested),
                    cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var payload = await response.Content.ReadFromJsonAsync<VariantSnapshotBatchResponse>(cancellationToken)
                        ?? throw new WishlistCatalogUnavailableException("Products returned an empty variant snapshot response.");
                    return payload.Items
                        .GroupBy(x => x.VariantId)
                        .ToDictionary(x => x.Key, x => x.Last().ToApplication());
                }

                if (attempt < 2 && IsTransient(response.StatusCode)) continue;
                throw new WishlistCatalogUnavailableException($"Products variant snapshot request failed with status {(int)response.StatusCode}.");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new WishlistCatalogUnavailableException("Products variant snapshot request timed out.");
            }
            catch (HttpRequestException) when (attempt < 2) { }
            catch (HttpRequestException exception)
            {
                throw new WishlistCatalogUnavailableException("Products variant snapshot request failed.", exception);
            }
        }

        throw new WishlistCatalogUnavailableException("Products variant snapshot request failed.");
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode == HttpStatusCode.RequestTimeout || (int)statusCode >= 500;

    private sealed record VariantSnapshotBatchRequest(IReadOnlyCollection<Guid> VariantIds);
    private sealed record VariantSnapshotBatchResponse(IReadOnlyCollection<VariantSnapshotResponse> Items);
    private sealed record VariantSnapshotResponse(
        Guid ProductId,
        Guid VariantId,
        string ProductName,
        string Sku,
        decimal? UnitPrice,
        string? Currency,
        Guid? PriceVersion,
        string Availability,
        DateTimeOffset? AvailabilityAsOfUtc,
        bool IsSellable,
        DateTimeOffset CalculatedAtUtc)
    {
        public WishlistVariantSnapshot ToApplication() => new(
            ProductId, VariantId, ProductName, Sku, UnitPrice, Currency, PriceVersion,
            Availability, AvailabilityAsOfUtc, IsSellable, CalculatedAtUtc);
    }
}
