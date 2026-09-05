namespace ESoft.CRM.Application.Wishlists;

public interface IWishlistCartClient
{
    Task<WishlistCartResult> SetItemAsync(Guid customerId, Guid productId, Guid variantId, int quantity,
        string idempotencyKey, CancellationToken cancellationToken);
}

public sealed record WishlistCartResult(Guid CustomerId, Guid ProductId, Guid VariantId, int Quantity,
    string ProductName, string Sku, decimal UnitPrice, string Currency, Guid PriceVersion,
    DateTimeOffset QuotedAtUtc, decimal CartSubtotal);

public sealed class WishlistCartUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
