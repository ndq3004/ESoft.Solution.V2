using ESoft.Contracts.Products.V1.Events;
using ESoft.Search.Domain;
using MassTransit;

namespace ESoft.Search.Infrastructure;

public static class ProductCatalogSearchMessagingRegistration
{
    public static void AddProductCatalogSearchConsumers(
        this IBusRegistrationConfigurator configurator)
    {
        configurator.AddConsumer<ProductPublishedConsumer>();
        configurator.AddConsumer<ProductChangedConsumer>();
        configurator.AddConsumer<ProductUnpublishedConsumer>();
        configurator.AddConsumer<ProductArchivedConsumer>();
    }

    public static void UseProductCatalogSearchEndpointPolicies(
        this IReceiveEndpointConfigurator endpoint,
        IRegistrationContext context)
    {
        endpoint.UseMessageRetry(retry =>
            retry.Incremental(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)));
        endpoint.UseInMemoryOutbox(context);
    }
}

public sealed class ProductPublishedConsumer(IProductSearchIndex index)
    : IConsumer<ProductPublished>
{
    public Task Consume(ConsumeContext<ProductPublished> context) =>
        index.UpsertIfNewerAsync(
            ProductSearchDocumentMapper.Map(
                context.Message.Snapshot,
                context.Message.AggregateVersion, context.Message.OccurredAtUtc),
            context.CancellationToken);
}

public sealed class ProductChangedConsumer(IProductSearchIndex index)
    : IConsumer<ProductChanged>
{
    public Task Consume(ConsumeContext<ProductChanged> context) =>
        index.UpsertIfNewerAsync(
            ProductSearchDocumentMapper.Map(
                context.Message.Snapshot,
                context.Message.AggregateVersion, context.Message.OccurredAtUtc),
            context.CancellationToken);
}

public sealed class ProductUnpublishedConsumer(IProductSearchIndex index)
    : IConsumer<ProductUnpublished>
{
    public Task Consume(ConsumeContext<ProductUnpublished> context) =>
        index.RemoveIfNotOlderAsync(
            context.Message.ProductId,
            context.Message.AggregateVersion,
            context.CancellationToken);
}

public sealed class ProductArchivedConsumer(IProductSearchIndex index)
    : IConsumer<ProductArchived>
{
    public Task Consume(ConsumeContext<ProductArchived> context) =>
        index.RemoveIfNotOlderAsync(
            context.Message.ProductId,
            context.Message.AggregateVersion,
            context.CancellationToken);
}

internal static class ProductSearchDocumentMapper
{
    public static SearchProduct Map(ProductCatalogSnapshot snapshot, long sourceVersion, DateTimeOffset occurredAtUtc)
    {
        var variants = snapshot.Variants
            .Select(variant => new SearchVariantSummary(
                variant.VariantId,
                variant.Sku,
                variant.CurrentBasePrice?.Amount,
                variant.IsActive && variant.CurrentBasePrice is not null))
            .ToArray();
        var availablePrices = variants
            .Where(variant => variant.IsAvailable && variant.Price is not null)
            .Select(variant => variant.Price!.Value)
            .ToArray();
        var category = snapshot.Categories.FirstOrDefault(candidate =>
                               candidate.CategoryId == snapshot.PrimaryCategoryId)
                           ?? snapshot.Categories
                               .Where(candidate => candidate.IsActive)
                               .OrderBy(candidate => candidate.SortOrder)
                               .FirstOrDefault();

        return new SearchProduct(
            snapshot.ProductId,
            snapshot.Name,
            snapshot.Description,
            category?.DisplayName ?? string.Empty,
            snapshot.Brand?.DisplayName ?? string.Empty,
            availablePrices.Length == 0 ? 0m : availablePrices.Min(),
            Rating: 0m,
            InStock: variants.Any(variant => variant.IsAvailable),
            sourceVersion,
            variants)
        {
            Attributes = snapshot.Attributes
                .GroupBy(attribute => attribute.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key.Trim().ToLowerInvariant(),
                    group => (IReadOnlyCollection<string>)group.Select(attribute => attribute.Value.Trim().ToLowerInvariant()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                    StringComparer.OrdinalIgnoreCase),
            PublishedAtUtc = snapshot.PublishedAtUtc ?? occurredAtUtc,
        };
    }
}
