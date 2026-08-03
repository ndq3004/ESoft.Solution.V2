using ESoft.Commerce.Primitives;
using ESoft.Products.Domain;

namespace ESoft.Products.Application.Products;

public sealed class ProductCommandHandlers(
    IProductRepository products,
    IProductCommandReceiptStore commandReceipts,
    ICatalogTaxonomyRepository taxonomy,
    ICatalogAuditWriter audit,
    ICatalogIntegrationEventPublisher events,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<CatalogCommandResult> HandleAsync(
        CreateProductCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var normalizedKey = ProductCreateIdempotency.NormalizeKey(command.IdempotencyKey);
        var requestFingerprint = ProductCreateIdempotency.Fingerprint(command);
        var existingReceipt = await commandReceipts.FindAsync(
            ProductCreateIdempotency.CommandType,
            normalizedKey,
            cancellationToken);
        if (existingReceipt is not null)
            return ResultFromMatchingReceipt(existingReceipt, requestFingerprint);

        Brand? brand = null;
        if (command.BrandId is { } brandId)
            brand = await taxonomy.GetBrandAsync(brandId, cancellationToken)
                ?? throw new KeyNotFoundException($"Brand '{brandId}' was not found.");

        var product = new Product(
            Guid.NewGuid(),
            command.Name,
            command.Description,
            rating: 0m,
            isActive: true,
            brand,
            categories: [],
            primaryCategoryId: null,
            optionDefinitions: [],
            variants: [],
            defaultVariantId: null,
            images: []);
        await products.AddAsync(product, cancellationToken);
        await commandReceipts.AddAsync(
            ProductCreateIdempotency.CommandType,
            normalizedKey,
            requestFingerprint,
            product.Id,
            product.Version,
            timeProvider.GetUtcNow(),
            cancellationToken);
        await audit.AppendAsync(
            Entry(product, "ProductCreated", actorId, correlationId, 0, new Dictionary<string, object?>
            {
                ["name"] = product.Name,
                ["brandId"] = product.BrandId
            }),
            cancellationToken);
        await events.ProductChangedAsync(product, correlationId, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new CatalogCommandResult(product.Id, product.Version);
        }
        catch (CatalogCommandReceiptUniqueException)
        {
            var winningReceipt = await commandReceipts.ResolveAfterUniqueConflictAsync(
                ProductCreateIdempotency.CommandType,
                normalizedKey,
                cancellationToken);
            if (winningReceipt is null)
                throw new CatalogConflictException(
                    "PRODUCT_CREATE_IDEMPOTENCY_RACE",
                    "The Product create request conflicted with another request using the same Idempotency-Key.");
            return ResultFromMatchingReceipt(winningReceipt, requestFingerprint);
        }
    }

    public async Task<CatalogCommandResult> HandleAsync(
        AddVariantCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var product = await LoadForUpdateAsync(command.ProductId, command.ExpectedVersion, cancellationToken);
        var sku = new Sku(command.Sku);
        if (await products.SkuExistsAsync(sku.Value, excludingVariantId: null, cancellationToken))
            throw new CatalogConflictException(
                "PRODUCT_SKU_GLOBAL_DUPLICATE",
                $"SKU '{sku.Value}' is already assigned to another Variant.");

        var oldVersion = product.Version;
        var variant = new ProductVariant(
            Guid.NewGuid(),
            sku,
            isActive: true,
            inStock: true,
            prices: [],
            optionValues: command.OptionValues.Select(value => new VariantOptionValue(value.Key, value.Value)));
        product.AddVariant(variant, command.IsDefault, timeProvider.GetUtcNow());
        await audit.AppendAsync(
            Entry(product, "VariantAdded", actorId, correlationId, oldVersion, new Dictionary<string, object?>
            {
                ["variantId"] = variant.Id,
                ["sku"] = variant.Sku.Value,
                ["isDefault"] = command.IsDefault
            }),
            cancellationToken);
        await events.VariantChangedAsync(product, variant, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CatalogCommandResult(variant.Id, product.Version);
    }

    public async Task<CatalogCommandResult> HandleAsync(
        UpdateProductCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var product = await LoadForUpdateAsync(command.ProductId, command.ExpectedVersion, cancellationToken);
        var brand = await taxonomy.GetBrandAsync(command.BrandId, cancellationToken)
            ?? throw new KeyNotFoundException($"Brand '{command.BrandId}' was not found.");
        var categories = new List<Category>(command.CategoryIds.Count);
        foreach (var categoryId in command.CategoryIds)
            categories.Add(await taxonomy.GetCategoryAsync(categoryId, cancellationToken)
                ?? throw new KeyNotFoundException($"Category '{categoryId}' was not found."));

        var oldVersion = product.Version;
        product.ReplaceDetails(
            command.Name,
            command.Description,
            brand,
            categories,
            command.PrimaryCategoryId,
            command.Attributes.Select(attribute => new ProductAttribute(attribute.Key, attribute.Value)),
            timeProvider.GetUtcNow());
        await audit.AppendAsync(
            Entry(product, "ProductUpdated", actorId, correlationId, oldVersion, new Dictionary<string, object?>
            {
                ["brandId"] = product.BrandId,
                ["primaryCategoryId"] = product.PrimaryCategoryId,
                ["categoryCount"] = product.Categories.Count,
                ["attributeKeys"] = product.Attributes.Select(attribute => attribute.NormalizedKey).ToArray()
            }),
            cancellationToken);
        await events.ProductChangedAsync(product, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CatalogCommandResult(product.Id, product.Version);
    }

    public Task<CatalogCommandResult> HandleAsync(
        ReplaceProductImagesCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken) => ReplaceImagesAsync(
            command.ProductId,
            command.ExpectedVersion,
            variantId: null,
            command.Images,
            actorId,
            correlationId,
            cancellationToken);

    public async Task<CatalogCommandResult> HandleAsync(
        ReplaceProductOptionDefinitionsCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var product = await LoadForUpdateAsync(command.ProductId, command.ExpectedVersion, cancellationToken);
        var options = command.Options.Select(option => new ProductOptionDefinition(
            option.Id,
            option.Key,
            option.DisplayName,
            option.DisplayOrder)).ToArray();
        var oldVersion = product.Version;
        product.ReplaceOptionDefinitions(options, timeProvider.GetUtcNow());
        await audit.AppendAsync(
            Entry(product, "ProductOptionDefinitionsReplaced", actorId, correlationId, oldVersion,
                new Dictionary<string, object?>
                {
                    ["optionIds"] = options.Select(option => option.Id).ToArray(),
                    ["optionKeys"] = options.Select(option => option.Key).ToArray()
                }),
            cancellationToken);
        await events.ProductChangedAsync(product, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CatalogCommandResult(product.Id, product.Version);
    }

    public Task<CatalogCommandResult> HandleAsync(
        ReplaceVariantImagesCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken) => ReplaceImagesAsync(
            command.ProductId,
            command.ExpectedVersion,
            command.VariantId,
            command.Images,
            actorId,
            correlationId,
            cancellationToken);

    public async Task<CatalogCommandResult> HandleAsync(
        ScheduleBasePriceCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var product = await LoadForUpdateAsync(command.ProductId, command.ExpectedVersion, cancellationToken);
        var oldVersion = product.Version;
        var price = new CatalogPrice(
            command.PriceVersion,
            new Money(command.Amount, command.Currency),
            command.EffectiveFromUtc,
            command.EffectiveToUtc);
        product.ScheduleBasePrice(command.VariantId, price, timeProvider.GetUtcNow());
        var variant = product.Variants.Single(item => item.Id == command.VariantId);
        await audit.AppendAsync(
            Entry(product, "BasePriceScheduled", actorId, correlationId, oldVersion, new Dictionary<string, object?>
            {
                ["variantId"] = variant.Id,
                ["priceVersion"] = price.Id,
                ["amount"] = price.UnitPrice.Amount,
                ["currency"] = price.UnitPrice.Currency.Code,
                ["effectiveFromUtc"] = price.EffectiveFromUtc,
                ["effectiveToUtc"] = price.EffectiveToUtc
            }),
            cancellationToken);
        await events.BasePriceChangedAsync(product, variant, price, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CatalogCommandResult(price.Id, product.Version);
    }

    public async Task<CatalogCommandResult> HandleAsync(
        ChangeProductLifecycleCommand command,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var product = await LoadForUpdateAsync(command.ProductId, command.ExpectedVersion, cancellationToken);
        var oldVersion = product.Version;
        var oldLifecycle = product.Lifecycle;
        switch (command.Target)
        {
            case ProductLifecycle.Published:
                product.Publish(command.OccurredAtUtc);
                break;
            case ProductLifecycle.Unpublished:
                product.Unpublish(command.OccurredAtUtc);
                break;
            case ProductLifecycle.Archived:
                product.Archive(command.OccurredAtUtc);
                break;
            default:
                throw new CatalogConflictException(
                    "PRODUCT_LIFECYCLE_TRANSITION_INVALID",
                    $"Product lifecycle cannot transition to '{command.Target}'.");
        }

        await audit.AppendAsync(
            Entry(product, "LifecycleChanged", actorId, correlationId, oldVersion, new Dictionary<string, object?>
            {
                ["from"] = oldLifecycle.ToString(),
                ["to"] = product.Lifecycle.ToString()
            }, command.OccurredAtUtc),
            cancellationToken);
        await events.LifecycleChangedAsync(product, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CatalogCommandResult(product.Id, product.Version);
    }

    private async Task<Product> LoadForUpdateAsync(
        Guid productId,
        long expectedVersion,
        CancellationToken cancellationToken)
    {
        var product = await products.GetAsync(productId, forUpdate: true, cancellationToken)
            ?? throw new KeyNotFoundException($"Product '{productId}' was not found.");
        if (product.Version != expectedVersion)
            throw new CatalogConcurrencyException(product.Version);
        return product;
    }

    private async Task<CatalogCommandResult> ReplaceImagesAsync(
        Guid productId,
        long expectedVersion,
        Guid? variantId,
        IReadOnlyCollection<CatalogImageInput> inputs,
        string actorId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var product = await LoadForUpdateAsync(productId, expectedVersion, cancellationToken);
        var images = inputs.Select(input => new CatalogImage(
            input.Id,
            input.AssetUri,
            input.AltText,
            input.DisplayOrder,
            input.ContentType,
            input.Width,
            input.Height)).ToArray();
        var oldVersion = product.Version;
        var occurredAtUtc = timeProvider.GetUtcNow();
        if (variantId is { } id)
            product.ReplaceVariantImages(id, images, occurredAtUtc);
        else
            product.ReplaceImages(images, occurredAtUtc);

        await audit.AppendAsync(
            Entry(
                product,
                variantId is null ? "ProductGalleryReplaced" : "VariantGalleryReplaced",
                actorId,
                correlationId,
                oldVersion,
                new Dictionary<string, object?>
                {
                    ["variantId"] = variantId,
                    ["imageIds"] = images.Select(image => image.Id).ToArray()
                }),
            cancellationToken);
        if (variantId is { } changedVariantId)
            await events.VariantChangedAsync(
                product,
                product.Variants.Single(variant => variant.Id == changedVariantId),
                correlationId,
                cancellationToken);
        else
            await events.ProductChangedAsync(product, correlationId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CatalogCommandResult(variantId ?? product.Id, product.Version);
    }

    private CatalogAuditEntry Entry(
        Product product,
        string action,
        string actorId,
        Guid correlationId,
        long oldVersion,
        IReadOnlyDictionary<string, object?> summary,
        DateTimeOffset? occurredAtUtc = null) => new(
            "Product",
            product.Id,
            action,
            actorId,
            correlationId,
            oldVersion,
            product.Version,
            occurredAtUtc ?? timeProvider.GetUtcNow(),
            summary);

    private static CatalogCommandResult ResultFromMatchingReceipt(
        ProductCommandReceiptSnapshot receipt,
        string requestFingerprint)
    {
        if (!string.Equals(receipt.RequestFingerprint, requestFingerprint, StringComparison.Ordinal))
            throw new CatalogConflictException(
                "PRODUCT_CREATE_IDEMPOTENCY_CONFLICT",
                "The Idempotency-Key was already used with a different Product create request.");

        return new CatalogCommandResult(receipt.ProductId, receipt.AggregateVersion);
    }
}
