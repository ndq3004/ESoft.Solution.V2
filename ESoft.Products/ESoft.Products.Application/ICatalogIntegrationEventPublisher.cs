using ESoft.Products.Domain;

namespace ESoft.Products.Application;

public interface ICatalogIntegrationEventPublisher
{
    Task ProductChangedAsync(Product product, Guid correlationId, CancellationToken cancellationToken);
    Task LifecycleChangedAsync(Product product, Guid correlationId, CancellationToken cancellationToken);
    Task VariantChangedAsync(
        Product product,
        ProductVariant variant,
        Guid correlationId,
        CancellationToken cancellationToken);
    Task BasePriceChangedAsync(
        Product product,
        ProductVariant variant,
        CatalogPrice price,
        Guid correlationId,
        CancellationToken cancellationToken);
}
