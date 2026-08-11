using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Products.V1.Events;
using ESoft.Products.Application;
using ESoft.Products.Domain;
using MassTransit;

namespace ESoft.Products.Infrastructure.Messaging;

public sealed class CatalogIntegrationEventPublisher(IPublishEndpoint publishEndpoint)
    : ICatalogIntegrationEventPublisher
{
    public Task ProductChangedAsync(
        Product product,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var occurredAtUtc = product.UpdatedAtUtc;
        var messageId = MessageId<ProductChanged>(product);
        var message = new ProductChanged(
            messageId,
            correlationId,
            product.Id,
            product.Version,
            occurredAtUtc,
            Snapshot(product, occurredAtUtc));
        return PublishAsync(message, messageId, correlationId, cancellationToken);
    }

    public Task LifecycleChangedAsync(
        Product product,
        Guid correlationId,
        CancellationToken cancellationToken) => product.Lifecycle switch
    {
        ProductLifecycle.Published => PublishLifecycleAsync<ProductPublished>(
            product,
            correlationId,
            (messageId, snapshot) => new ProductPublished(
                messageId,
                correlationId,
                product.Id,
                product.Version,
                product.UpdatedAtUtc,
                snapshot),
            cancellationToken),
        ProductLifecycle.Unpublished => PublishLifecycleAsync<ProductUnpublished>(
            product,
            correlationId,
            (messageId, snapshot) => new ProductUnpublished(
                messageId,
                correlationId,
                product.Id,
                product.Version,
                product.UpdatedAtUtc,
                snapshot),
            cancellationToken),
        ProductLifecycle.Archived => PublishLifecycleAsync<ProductArchived>(
            product,
            correlationId,
            (messageId, snapshot) => new ProductArchived(
                messageId,
                correlationId,
                product.Id,
                product.Version,
                product.UpdatedAtUtc,
                snapshot),
            cancellationToken),
        _ => throw new InvalidOperationException(
            $"Lifecycle '{product.Lifecycle}' does not have a catalog integration event.")
    };

    public Task VariantChangedAsync(
        Product product,
        ProductVariant variant,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var occurredAtUtc = product.UpdatedAtUtc;
        var messageId = MessageId<VariantChanged>(product);
        var message = new VariantChanged(
            messageId,
            correlationId,
            product.Id,
            product.Version,
            occurredAtUtc,
            VariantSnapshot(variant, occurredAtUtc),
            Snapshot(product, occurredAtUtc));
        return PublishAsync(message, messageId, correlationId, cancellationToken);
    }

    public Task BasePriceChangedAsync(
        Product product,
        ProductVariant variant,
        CatalogPrice price,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var occurredAtUtc = product.UpdatedAtUtc;
        var messageId = MessageId<VariantBasePriceChanged>(product);
        var message = new VariantBasePriceChanged(
            messageId,
            correlationId,
            product.Id,
            product.Version,
            occurredAtUtc,
            variant.Id,
            PriceSnapshot(price),
            Snapshot(product, occurredAtUtc));
        return PublishAsync(message, messageId, correlationId, cancellationToken);
    }

    private Task PublishLifecycleAsync<T>(
        Product product,
        Guid correlationId,
        Func<Guid, ProductCatalogSnapshot, T> create,
        CancellationToken cancellationToken)
        where T : class
    {
        var messageId = MessageId<T>(product);
        var message = create(messageId, Snapshot(product, product.UpdatedAtUtc));
        return PublishAsync(message, messageId, correlationId, cancellationToken);
    }

    private Task PublishAsync<T>(
        T message,
        Guid messageId,
        Guid correlationId,
        CancellationToken cancellationToken)
        where T : class => publishEndpoint.Publish(
            message,
            context =>
            {
                context.MessageId = messageId;
                context.CorrelationId = correlationId;
            },
            cancellationToken);

    private static Guid MessageId<T>(Product product) => MessageIdentity.Create(
        product.Id,
        $"{typeof(T).FullName ?? typeof(T).Name}:{product.Version}");

    private static ProductCatalogSnapshot Snapshot(Product product, DateTimeOffset occurredAtUtc) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Lifecycle.ToString(),
        product.IsActive,
        product.BrandId is { } brandId
            ? new ProductBrandSnapshot(brandId, product.Brand, product.BrandIsActive)
            : null,
        product.Categories.Select(category => new ProductCategorySnapshot(
            category.Id,
            category.DisplayName,
            category.ParentId,
            category.IsActive,
            category.SortOrder)).ToArray(),
        product.PrimaryCategoryId,
        product.Attributes.Select(attribute =>
            new ProductAttributeSnapshot(attribute.Key, attribute.Value)).ToArray(),
        product.OptionDefinitions.Select(option => new ProductOptionDefinitionSnapshot(
            option.Id,
            option.Key,
            option.DisplayName,
            option.DisplayOrder)).ToArray(),
        product.DefaultVariantId,
        product.Variants.Select(variant => VariantSnapshot(variant, occurredAtUtc)).ToArray(),
        product.Images.Select(ImageSnapshot).ToArray(),
        product.PublishedAtUtc);

    private static ProductVariantSnapshot VariantSnapshot(
        ProductVariant variant,
        DateTimeOffset occurredAtUtc) => new(
        variant.Id,
        variant.Sku.Value,
        variant.IsActive,
        variant.OptionValues.Select(value =>
            new VariantOptionValueSnapshot(value.OptionDefinitionId, value.Value)).ToArray(),
        variant.Prices.SingleOrDefault(price =>
            price.EffectiveFromUtc <= occurredAtUtc &&
            (price.EffectiveToUtc is null || occurredAtUtc < price.EffectiveToUtc)) is { } price
                ? PriceSnapshot(price)
                : null,
        variant.Images.Select(ImageSnapshot).ToArray());

    private static BasePriceSnapshot PriceSnapshot(CatalogPrice price) => new(
        price.Id,
        price.UnitPrice.Amount,
        price.UnitPrice.Currency.Code,
        price.EffectiveFromUtc,
        price.EffectiveToUtc);

    private static ProductImageSnapshot ImageSnapshot(CatalogImage image) => new(
        image.Id,
        image.AssetUri,
        image.AltText,
        image.DisplayOrder,
        image.ContentType,
        image.Width,
        image.Height);
}
