using ESoft.Contracts.Common.V1;
using ESoft.Contracts.Inventory.V1.Commands;
using ESoft.Contracts.Inventory.V1.Events;
using ESoft.Contracts.Products.V1.Events;
using ESoft.Inventory.Worker.Application;
using ESoft.Inventory.Worker.Consumers;
using ESoft.Inventory.Worker.Domain;
using ESoft.Inventory.Worker.Infrastructure;
using ESoft.Products.Application;
using ESoft.Products.Application.Availability;
using ESoft.Products.Application.Products;
using ESoft.Products.Domain;
using ESoft.Products.Infrastructure.Availability;
using ESoft.Products.Infrastructure.Auditing;
using ESoft.Products.Infrastructure.Messaging;
using ESoft.Products.Infrastructure.Persistence;
using ESoft.Search.Domain;
using ESoft.Search.Infrastructure;
using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using MassTransit.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace ESoft.Feature1.Tests;

public sealed class CatalogMessagingTests
{
    private static readonly Guid CorrelationId =
        Guid.Parse("60000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task ProductPublishedCarriesMessageAggregateAndCorrelationIdentity()
    {
        await using var provider = PublisherProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var product = ProductFixture.Publishable();
            product.Publish(ProductFixture.Now);
            await using var scope = provider.CreateAsyncScope();
            var publisher = scope.ServiceProvider.GetRequiredService<ICatalogIntegrationEventPublisher>();

            await publisher.LifecycleChangedAsync(product, CorrelationId, default);

            var published = Assert.Single(
                await CollectAsync(harness.Published.SelectAsync<ProductPublished>()));
            Assert.Equal(
                MessageIdentity.Create(product.Id, $"{typeof(ProductPublished).FullName}:{product.Version}"),
                published.Context.MessageId);
            Assert.Equal(published.Context.Message.MessageId, published.Context.MessageId);
            Assert.Equal(product.Id, published.Context.Message.ProductId);
            Assert.Equal(product.Version, published.Context.Message.AggregateVersion);
            Assert.Equal(CorrelationId, published.Context.Message.CorrelationId);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task PublishingProductCommitsProductAuditAndOutboxAtomically()
    {
        await using var fixture = new OutboxFixture();
        await using var scope = fixture.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ProductCommandHandlers>();

        var result = await handler.HandleAsync(
            new CreateProductCommand(
                "Outbox product",
                "Atomic catalog write",
                BrandId: null,
                "outbox-atomic-001"),
            "catalog-admin",
            CorrelationId,
            default);

        var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.True(await db.Products.AnyAsync(product => product.Id == result.Id));
        Assert.True(await db.CatalogAudit.AnyAsync(record => record.EntityId == result.Id));
        var outbox = Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
        Assert.Equal(
            MessageIdentity.Create(result.Id, $"{typeof(ProductChanged).FullName}:{result.Version}"),
            outbox.MessageId);
    }

    [Fact]
    public async Task ReplayingCreateCommitsOneProductAuditReceiptAndOutboxEvent()
    {
        await using var fixture = new OutboxFixture();
        await using var scope = fixture.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ProductCommandHandlers>();
        var command = new CreateProductCommand(
            "Replay product",
            "Atomic replay",
            BrandId: null,
            "handler-replay-001");

        var first = await handler.HandleAsync(command, "catalog-admin", CorrelationId, default);
        var replay = await handler.HandleAsync(command, "catalog-admin", CorrelationId, default);

        Assert.Equal(first, replay);
        var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Single(await db.Products.ToListAsync());
        Assert.Single(await db.CatalogAudit.ToListAsync());
        Assert.Single(await db.ProductCommandReceipts.ToListAsync());
        Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
    }

    [Fact]
    public async Task ReplayingCreateKeyWithDifferentFingerprintDoesNotWriteAnythingElse()
    {
        await using var fixture = new OutboxFixture();
        await using var scope = fixture.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ProductCommandHandlers>();
        await handler.HandleAsync(
            new CreateProductCommand("Original", "Description", null, "handler-conflict-001"),
            "catalog-admin",
            CorrelationId,
            default);

        var conflict = await Assert.ThrowsAsync<CatalogConflictException>(() => handler.HandleAsync(
            new CreateProductCommand("Changed", "Description", null, "handler-conflict-001"),
            "catalog-admin",
            CorrelationId,
            default));

        Assert.Equal("PRODUCT_CREATE_IDEMPOTENCY_CONFLICT", conflict.Code);
        var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Single(await db.Products.ToListAsync());
        Assert.Single(await db.CatalogAudit.ToListAsync());
        Assert.Single(await db.ProductCommandReceipts.ToListAsync());
        Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
    }

    [Fact]
    public async Task ProductCommandReceiptKeyIsDatabaseUnique()
    {
        await using var fixture = new OutboxFixture();
        var product = ProductFixture.Draft();
        await fixture.SeedAsync(product);
        await using (var firstScope = fixture.Services.CreateAsyncScope())
        {
            var db = firstScope.ServiceProvider.GetRequiredService<ProductsDbContext>();
            db.ProductCommandReceipts.Add(new ProductCommandReceipt(
                "CreateProductV1",
                "DATABASE-UNIQUE-001",
                new string('A', 64),
                product.Id,
                0,
                ProductFixture.Now));
            await db.SaveChangesAsync();
        }

        await using var duplicateScope = fixture.Services.CreateAsyncScope();
        var duplicateDb = duplicateScope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        duplicateDb.ProductCommandReceipts.Add(new ProductCommandReceipt(
            "CreateProductV1",
            "DATABASE-UNIQUE-001",
            new string('B', 64),
            product.Id,
            0,
            ProductFixture.Now));

        await Assert.ThrowsAsync<DbUpdateException>(() => duplicateDb.SaveChangesAsync());
    }

    [Fact]
    public async Task DatabaseReceiptRaceReloadsWinningResultWithoutPersistingLoser()
    {
        var winnerId = Guid.Parse("60000000-0000-0000-0000-000000000099");
        var command = new CreateProductCommand(
            "Concurrent product",
            "Same request",
            null,
            "database-race-001");
        await using var fixture = new OutboxFixture(services =>
        {
            services.RemoveAll<ICatalogUnitOfWork>();
            services.AddScoped<ICatalogUnitOfWork>(provider => new WinningReceiptRaceUnitOfWork(
                provider.GetRequiredService<ProductsDbContext>(),
                provider.GetRequiredService<SqliteConnection>(),
                command,
                winnerId));
        });
        await using var scope = fixture.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ProductCommandHandlers>();

        var result = await handler.HandleAsync(command, "catalog-admin", CorrelationId, default);

        Assert.Equal(new CatalogCommandResult(winnerId, 0), result);
        var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Equal(winnerId, Assert.Single(await db.Products.AsNoTracking().ToListAsync()).Id);
        Assert.Single(await db.ProductCommandReceipts.AsNoTracking().ToListAsync());
        Assert.Empty(await db.CatalogAudit.AsNoTracking().ToListAsync());
        Assert.Empty(await db.Set<OutboxMessage>().AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task DuplicateCommandDoesNotCreateDuplicateCatalogEvent()
    {
        await using var fixture = new OutboxFixture();
        var product = ProductFixture.Draft();
        await fixture.SeedAsync(product);

        await using (var firstScope = fixture.Services.CreateAsyncScope())
        {
            var handler = firstScope.ServiceProvider.GetRequiredService<ProductCommandHandlers>();
            await handler.HandleAsync(
                new ReplaceProductImagesCommand(product.Id, 0, [ImageInput(Guid.NewGuid())]),
                "catalog-admin",
                CorrelationId,
                default);
        }

        await using (var retryScope = fixture.Services.CreateAsyncScope())
        {
            var handler = retryScope.ServiceProvider.GetRequiredService<ProductCommandHandlers>();
            await Assert.ThrowsAsync<CatalogConcurrencyException>(() => handler.HandleAsync(
                new ReplaceProductImagesCommand(product.Id, 0, [ImageInput(Guid.NewGuid())]),
                "catalog-admin",
                CorrelationId,
                default));
        }

        await using var assertionScope = fixture.Services.CreateAsyncScope();
        var db = assertionScope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
    }

    [Fact]
    public async Task ProductChangedSnapshotContainsStableProductAndVariantIdentifiers()
    {
        await using var provider = PublisherProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var product = ProductFixture.PublishableWithOptions(
                "BLUE-SHIRT",
                ProductFixture.Variant("BLUE-SHIRT", ("Color", "Blue")),
                ProductFixture.Variant("RED-SHIRT", ("Color", "Red")));
            await using var scope = provider.CreateAsyncScope();
            var publisher = scope.ServiceProvider.GetRequiredService<ICatalogIntegrationEventPublisher>();

            await publisher.ProductChangedAsync(product, CorrelationId, default);

            var message = Assert.Single(
                await CollectAsync(harness.Published.SelectAsync<ProductChanged>())).Context.Message;
            Assert.Equal(product.Id, message.Snapshot.ProductId);
            Assert.Equal(product.DefaultVariantId, message.Snapshot.DefaultVariantId);
            Assert.Equal(
                product.Variants.Select(variant => variant.Id).Order(),
                message.Snapshot.Variants.Select(variant => variant.VariantId).Order());
            Assert.Equal(
                product.Variants.Select(variant => variant.Sku.Value).Order(),
                message.Snapshot.Variants.Select(variant => variant.Sku).Order());
            Assert.Equal(product.BrandId, message.Snapshot.Brand!.BrandId);
            Assert.Equal(product.PrimaryCategoryId, message.Snapshot.PrimaryCategoryId);
            Assert.Equal(product.Images.Single().Id, message.Snapshot.Images.Single().ImageId);
            Assert.All(message.Snapshot.Variants, variant => Assert.NotNull(variant.CurrentBasePrice));
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task VariantChangesUseDedicatedVersionedContract()
    {
        await using var provider = PublisherProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var product = ProductFixture.Publishable();
            var variant = product.Variants.Single();
            await using var scope = provider.CreateAsyncScope();
            var publisher = scope.ServiceProvider.GetRequiredService<ICatalogIntegrationEventPublisher>();

            await publisher.VariantChangedAsync(product, variant, CorrelationId, default);

            var message = Assert.Single(
                await CollectAsync(harness.Published.SelectAsync<VariantChanged>())).Context.Message;
            Assert.Equal(product.Id, message.ProductId);
            Assert.Equal(variant.Id, message.Variant.VariantId);
            Assert.Equal(variant.Sku.Value, message.Variant.Sku);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task ProductChangedSnapshotPreservesInactiveBrandState()
    {
        await using var provider = PublisherProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var product = ProductFixture.PublishableWithTaxonomyState(
                brandIsActive: false,
                primaryCategoryIsActive: true);
            await using var scope = provider.CreateAsyncScope();
            var publisher = scope.ServiceProvider.GetRequiredService<ICatalogIntegrationEventPublisher>();

            await publisher.ProductChangedAsync(product, CorrelationId, default);

            var message = Assert.Single(
                await CollectAsync(harness.Published.SelectAsync<ProductChanged>())).Context.Message;
            Assert.False(message.Snapshot.Brand!.IsActive);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task BasePriceChangesCarryScheduledPriceSnapshot()
    {
        await using var provider = PublisherProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var product = ProductFixture.Publishable();
            var variant = product.Variants.Single();
            var price = new CatalogPrice(
                Guid.Parse("60000000-0000-0000-0000-000000000002"),
                ProductFixture.Usd(27.50m),
                ProductFixture.Now.AddDays(1));
            product.ScheduleBasePrice(variant.Id, price, ProductFixture.Now);
            await using var scope = provider.CreateAsyncScope();
            var publisher = scope.ServiceProvider.GetRequiredService<ICatalogIntegrationEventPublisher>();

            await publisher.BasePriceChangedAsync(product, variant, price, CorrelationId, default);

            var message = Assert.Single(
                await CollectAsync(harness.Published.SelectAsync<VariantBasePriceChanged>())).Context.Message;
            Assert.Equal(variant.Id, message.VariantId);
            Assert.Equal(price.Id, message.BasePrice.PriceVersion);
            Assert.Equal(27.50m, message.BasePrice.Amount);
            Assert.Equal("USD", message.BasePrice.Currency);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task LifecycleChangesUsePublishedUnpublishedAndArchivedContracts()
    {
        await using var provider = PublisherProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            await using var scope = provider.CreateAsyncScope();
            var publisher = scope.ServiceProvider.GetRequiredService<ICatalogIntegrationEventPublisher>();
            var published = ProductFixture.Publishable();
            published.Publish(ProductFixture.Now);
            await publisher.LifecycleChangedAsync(published, CorrelationId, default);
            published.Unpublish(ProductFixture.Now.AddMinutes(1));
            await publisher.LifecycleChangedAsync(published, CorrelationId, default);
            var archived = ProductFixture.Draft();
            archived.Archive(ProductFixture.Now);
            await publisher.LifecycleChangedAsync(archived, CorrelationId, default);

            Assert.Single(await CollectAsync(harness.Published.SelectAsync<ProductPublished>()));
            Assert.Single(await CollectAsync(harness.Published.SelectAsync<ProductUnpublished>()));
            Assert.Single(await CollectAsync(harness.Published.SelectAsync<ProductArchived>()));
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task AddingVariantEnqueuesVariantChangedEvent()
    {
        await using var fixture = new OutboxFixture();
        var product = ProductFixture.Draft();
        await fixture.SeedAsync(product);
        await using var scope = fixture.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ProductCommandHandlers>();

        await handler.HandleAsync(
            new AddVariantCommand(product.Id, 0, "OUTBOX-VARIANT", new Dictionary<Guid, string>(), true),
            "catalog-admin",
            CorrelationId,
            default);

        var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        var outbox = Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
        Assert.Contains(nameof(VariantChanged), outbox.MessageType, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InventoryPublishesAvailabilityAfterReserveAndRelease()
    {
        await using var fixture = new InventoryAvailabilityFixture();
        await fixture.Harness.Start();
        try
        {
            var stock = await fixture.StockAsync();
            var orderId = Guid.Parse("60000000-0000-0000-0000-000000000010");
            await fixture.Harness.Bus.Publish(new ReserveInventory(
                Guid.NewGuid(),
                CorrelationId,
                ProductFixture.Now,
                orderId,
                [new OrderLine(stock.ProductId, 100, 10m, stock.VariantId, stock.Sku)]));
            Assert.True(await fixture.Harness.Consumed.Any<ReserveInventory>());

            await fixture.Harness.Bus.Publish(new ReleaseInventory(
                Guid.NewGuid(),
                CorrelationId,
                ProductFixture.Now.AddMinutes(1),
                orderId));
            Assert.True(await fixture.Harness.Consumed.Any<ReleaseInventory>());

            var published = await CollectAsync(
                fixture.Harness.Published.SelectAsync<VariantAvailabilityChanged>());
            Assert.Collection(
                published.OrderBy(message => message.Context.Message.AvailabilityVersion),
                reserved => AssertAvailability(reserved, stock, 2, inStock: false),
                released => AssertAvailability(released, stock, 3, inStock: true));
        }
        finally
        {
            await fixture.Harness.Stop();
        }
    }

    [Fact]
    public async Task ProductsAppliesOnlyHigherAvailabilityVersion()
    {
        await using var fixture = new ProductsAvailabilityFixture();
        await fixture.PublishAsync(AvailabilityChanged(version: 3, inStock: false, sku: "  mixed-case-sku "));
        await fixture.PublishAsync(AvailabilityChanged(version: 5, inStock: true, sku: "mixed-case-sku"));

        var projection = await fixture.ProjectionAsync();
        Assert.Equal(5, projection.SourceVersion);
        Assert.Equal("MIXED-CASE-SKU", projection.NormalizedSku);
        Assert.Equal("InStock", projection.Availability);
    }

    [Fact]
    public async Task DuplicateAvailabilityEventIsIdempotent()
    {
        await using var fixture = new ProductsAvailabilityFixture();
        var message = AvailabilityChanged(version: 7, inStock: true);

        await fixture.PublishAsync(message);
        await fixture.PublishAsync(message);

        var projections = await fixture.ProjectionsAsync();
        Assert.Single(projections);
        Assert.Equal(7, projections[0].SourceVersion);
    }

    [Fact]
    public async Task OutOfOrderEventCannotRegressAvailability()
    {
        await using var fixture = new ProductsAvailabilityFixture();
        await fixture.PublishAsync(AvailabilityChanged(version: 9, inStock: true));
        await fixture.PublishAsync(AvailabilityChanged(version: 8, inStock: false));

        var projection = await fixture.ProjectionAsync();
        Assert.Equal(9, projection.SourceVersion);
        Assert.Equal("InStock", projection.Availability);
    }

    private static ServiceProvider PublisherProvider()
    {
        var services = new ServiceCollection();
        services.AddMassTransitTestHarness();
        services.AddScoped<ICatalogIntegrationEventPublisher, CatalogIntegrationEventPublisher>();
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static VariantAvailabilityChanged AvailabilityChanged(
        long version,
        bool inStock,
        string sku = "AVAILABILITY-001")
    {
        var variantId = Guid.Parse("60000000-0000-0000-0000-000000000020");
        return new(
            MessageIdentity.Create(variantId, $"availability:{version}"),
            CorrelationId,
            Guid.Parse("60000000-0000-0000-0000-000000000021"),
            variantId,
            sku,
            version,
            inStock,
            ProductFixture.Now.AddSeconds(version));
    }

    private static void AssertAvailability(
        IPublishedMessage<VariantAvailabilityChanged> received,
        StockItem stock,
        long expectedVersion,
        bool inStock)
    {
        var message = received.Context.Message;
        Assert.Equal(stock.ProductId, message.ProductId);
        Assert.Equal(stock.VariantId, message.VariantId);
        Assert.Equal(stock.Sku, message.Sku);
        Assert.Equal(expectedVersion, message.AvailabilityVersion);
        Assert.Equal(inStock, message.InStock);
        Assert.Equal(CorrelationId, message.CorrelationId);
        Assert.Equal(
            MessageIdentity.Create(message.VariantId, $"availability:{expectedVersion}"),
            message.MessageId);
        Assert.Equal(message.MessageId, received.Context.MessageId);
    }

    private static CatalogImageInput ImageInput(Guid id) => new(
        id,
        $"https://assets.example.test/{id:N}.jpg",
        "Catalog image",
        0,
        "image/jpeg",
        800,
        800);

    private static async Task<List<T>> CollectAsync<T>(IAsyncEnumerable<T> source)
    {
        var items = new List<T>();
        await foreach (var item in source)
            items.Add(item);
        return items;
    }

    private sealed class OutboxFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        public OutboxFixture(Action<IServiceCollection>? configure = null)
        {
            _connection.Open();
            var services = new ServiceCollection();
            services.AddSingleton(_connection);
            services.AddDbContext<ProductsDbContext>((provider, options) =>
                options.UseSqlite(provider.GetRequiredService<SqliteConnection>()));
            services.AddScoped<EfProductRepository>();
            services.AddScoped<IProductRepository>(provider =>
                provider.GetRequiredService<EfProductRepository>());
            services.AddScoped<ICatalogTaxonomyRepository, EfCatalogTaxonomyRepository>();
            services.AddScoped<IProductCommandReceiptStore, EfProductCommandReceiptStore>();
            services.AddScoped<ICatalogAuditWriter, EfCatalogAuditWriter>();
            services.AddScoped<ICatalogUnitOfWork, EfCatalogUnitOfWork>();
            services.AddScoped<ICatalogIntegrationEventPublisher, CatalogIntegrationEventPublisher>();
            services.AddScoped<ProductCommandHandlers>();
            services.AddSingleton(TimeProvider.System);
            services.AddMassTransit(config =>
            {
                config.AddEntityFrameworkOutbox<ProductsDbContext>(outbox =>
                {
                    outbox.UseSqlServer();
                    outbox.UseBusOutbox();
                });
                config.UsingInMemory((context, bus) => bus.ConfigureEndpoints(context));
            });
            configure?.Invoke(services);
            Services = services.BuildServiceProvider(validateScopes: true);

            using var scope = Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ProductsDbContext>().Database.EnsureCreated();
        }

        public ServiceProvider Services { get; }

        public async Task SeedAsync(Product product)
        {
            await using var scope = Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await Services.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class InventoryAvailabilityFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        private readonly ServiceProvider _services;

        public InventoryAvailabilityFixture()
        {
            _connection.Open();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(_connection);
            services.AddDbContext<InventoryDbContext>((provider, options) =>
                options.UseSqlite(provider.GetRequiredService<SqliteConnection>()));
            services.AddScoped<IInventoryRepository, EfInventoryRepository>();
            services.AddMediatR(config =>
                config.RegisterServicesFromAssemblyContaining<ReserveInventoryCommand>());
            services.AddMassTransitTestHarness(config =>
            {
                config.AddConsumer<ReserveInventoryConsumer>();
                config.AddConsumer<ReleaseInventoryConsumer>();
            });
            _services = services.BuildServiceProvider(validateScopes: true);
            using var scope = _services.CreateScope();
            scope.ServiceProvider.GetRequiredService<InventoryDbContext>().Database.EnsureCreated();
            Harness = _services.GetRequiredService<ITestHarness>();
        }

        public ITestHarness Harness { get; }

        public async Task<StockItem> StockAsync()
        {
            await using var scope = _services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<InventoryDbContext>()
                .StockItems.AsNoTracking().OrderBy(item => item.Id).FirstAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await _services.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class ProductsAvailabilityFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        private readonly ServiceProvider _services;

        public ProductsAvailabilityFixture()
        {
            _connection.Open();
            var services = new ServiceCollection();
            services.AddSingleton(_connection);
            services.AddDbContext<ProductsDbContext>((provider, options) =>
                options.UseSqlite(provider.GetRequiredService<SqliteConnection>()));
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<AvailabilityProjectionService>();
            services.AddMassTransitTestHarness(config =>
                config.AddConsumer<VariantAvailabilityChangedConsumer>());
            _services = services.BuildServiceProvider(validateScopes: true);
            using var scope = _services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ProductsDbContext>().Database.EnsureCreated();
            Harness = _services.GetRequiredService<ITestHarness>();
            Harness.Start().GetAwaiter().GetResult();
        }

        private ITestHarness Harness { get; }

        public async Task PublishAsync(VariantAvailabilityChanged message)
        {
            var deliveryId = Guid.NewGuid();
            await Harness.Bus.Publish(message, context => context.ConversationId = deliveryId);
            Assert.True(await Harness.Consumed.Any<VariantAvailabilityChanged>(
                context => context.Context.ConversationId == deliveryId));
        }

        public async Task<VariantAvailabilityProjection> ProjectionAsync() =>
            Assert.Single(await ProjectionsAsync());

        public async Task<List<VariantAvailabilityProjection>> ProjectionsAsync()
        {
            await using var scope = _services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ProductsDbContext>()
                .VariantAvailability.AsNoTracking().ToListAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await Harness.Stop();
            await _services.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }


    private sealed class WinningReceiptRaceUnitOfWork(
        ProductsDbContext losingDb,
        SqliteConnection connection,
        CreateProductCommand command,
        Guid winnerId) : ICatalogUnitOfWork
    {
        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            await using (var winningDb = new ProductsDbContext(
                             new DbContextOptionsBuilder<ProductsDbContext>()
                                 .UseSqlite(connection)
                                 .Options))
            {
                winningDb.Products.Add(new Product(
                    winnerId,
                    command.Name,
                    command.Description,
                    rating: 0m,
                    isActive: true,
                    brand: null,
                    categories: [],
                    primaryCategoryId: null,
                    optionDefinitions: [],
                    variants: [],
                    defaultVariantId: null,
                    images: []));
                winningDb.ProductCommandReceipts.Add(new ProductCommandReceipt(
                    ProductCreateIdempotency.CommandType,
                    ProductCreateIdempotency.NormalizeKey(command.IdempotencyKey),
                    ProductCreateIdempotency.Fingerprint(command),
                    winnerId,
                    0,
                    ProductFixture.Now));
                await winningDb.SaveChangesAsync(cancellationToken);
            }

            await new EfCatalogUnitOfWork(losingDb).SaveChangesAsync(cancellationToken);
        }
    }
}

public sealed class SearchCatalogSynchronizationTests
{
    private static readonly Guid ProductId =
        Guid.Parse("60000000-0000-0000-0000-000000000030");
    private static readonly Guid CorrelationId =
        Guid.Parse("60000000-0000-0000-0000-000000000031");
    private static readonly DateTimeOffset OccurredAtUtc =
        new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ProductPublishedCreatesSearchDocument()
    {
        await using var fixture = new SearchCatalogFixture();

        await fixture.PublishAsync(Published(version: 3, name: "Trail runner"));

        var document = Assert.Single(await fixture.DocumentsAsync());
        Assert.Equal(ProductId, document.ProductId);
        Assert.Equal(3, document.SourceVersion);
        Assert.Equal("Trail runner", document.Name);
        Assert.Equal("Footwear", document.Category);
        Assert.Equal("Acme", document.Brand);
        Assert.Equal(20m, document.Price);
        Assert.True(document.InStock);
        Assert.Collection(
            document.Variants.OrderBy(variant => variant.Sku),
            inactive =>
            {
                Assert.Equal("INACTIVE-LOW", inactive.Sku);
                Assert.Equal(10m, inactive.Price);
                Assert.False(inactive.IsAvailable);
            },
            active =>
            {
                Assert.Equal("TRAIL-RUNNER", active.Sku);
                Assert.Equal(20m, active.Price);
                Assert.True(active.IsAvailable);
            });
    }

    [Fact]
    public async Task ProductChangedUpdatesOnlyWhenAggregateVersionIsHigher()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 3, name: "Current"));

        await fixture.PublishAsync(Changed(version: 2, name: "Stale"));
        await fixture.PublishAsync(Changed(version: 4, name: "Newest"));

        var document = Assert.Single(await fixture.DocumentsAsync());
        Assert.Equal(4, document.SourceVersion);
        Assert.Equal("Newest", document.Name);
    }

    [Fact]
    public async Task ProductUnpublishedRemovesSearchDocument()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 3, name: "Published"));

        await fixture.PublishAsync(Unpublished(version: 4));

        Assert.Empty(await fixture.DocumentsAsync());
    }

    [Fact]
    public async Task ProductArchivedRemovesSearchDocument()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 3, name: "Published"));

        await fixture.PublishAsync(Archived(version: 4));

        Assert.Empty(await fixture.DocumentsAsync());
    }

    [Fact]
    public async Task DuplicateProductEventIsIdempotent()
    {
        await using var fixture = new SearchCatalogFixture();
        var message = Published(version: 3, name: "Published once");

        await fixture.PublishAsync(message);
        await fixture.PublishAsync(message);

        var document = Assert.Single(await fixture.DocumentsAsync());
        Assert.Equal(3, document.SourceVersion);
        Assert.Equal("Published once", document.Name);
    }

    [Fact]
    public async Task OlderUnpublishedEventDoesNotRemoveNewerSearchDocument()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 5, name: "Current"));

        await fixture.PublishAsync(Unpublished(version: 4));

        var document = Assert.Single(await fixture.DocumentsAsync());
        Assert.Equal(5, document.SourceVersion);
        Assert.Equal("Current", document.Name);
    }

    [Fact]
    public async Task RemovedProductRejectsOlderPublishedEvent()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 3, name: "Published"));
        await fixture.PublishAsync(Unpublished(version: 5));

        await fixture.PublishAsync(Published(version: 4, name: "Stale replay"));

        Assert.Empty(await fixture.DocumentsAsync());
    }

    [Fact]
    public async Task ManualIndexDoesNotLowerSearchEventWatermark()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 5, name: "Event version five"));
        await fixture.IndexManuallyAsync("Manual replacement");

        await fixture.PublishAsync(Changed(version: 4, name: "Stale event version four"));

        var document = Assert.Single(await fixture.DocumentsAsync());
        Assert.Equal("Manual replacement", document.Name);
        Assert.Equal(0, document.SourceVersion);
    }

    [Fact]
    public async Task ManualIndexDoesNotEraseSearchRemovalTombstone()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 3, name: "Published"));
        await fixture.PublishAsync(Unpublished(version: 5));
        await fixture.IndexManuallyAsync("Manual after removal");

        await fixture.PublishAsync(Published(version: 4, name: "Stale replay"));

        var document = Assert.Single(await fixture.DocumentsAsync());
        Assert.Equal("Manual after removal", document.Name);
        Assert.Equal(0, document.SourceVersion);
    }

    [Fact]
    public async Task EqualVersionUpsertDoesNotReplaceSearchDocument()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 5, name: "First at version five"));

        await fixture.PublishAsync(Changed(version: 5, name: "Second at version five"));

        var document = Assert.Single(await fixture.DocumentsAsync());
        Assert.Equal("First at version five", document.Name);
        Assert.Equal(5, document.SourceVersion);
    }

    [Fact]
    public async Task EqualVersionRemovalRemovesSearchDocument()
    {
        await using var fixture = new SearchCatalogFixture();
        await fixture.PublishAsync(Published(version: 5, name: "Published"));

        await fixture.PublishAsync(Unpublished(version: 5));

        Assert.Empty(await fixture.DocumentsAsync());
    }

    [Fact]
    public async Task SearchEndpointRegistrationRetriesAndDiscardsFailedAttemptOutbox()
    {
        var services = new ServiceCollection();
        services.AddSingleton<SearchEndpointPolicyProbeState>();
        services.AddMassTransitTestHarness(config =>
        {
            config.AddConsumer<SearchEndpointPolicyProbeConsumer>();
            config.AddConfigureEndpointsCallback((context, _, endpoint) =>
                endpoint.UseProductCatalogSearchEndpointPolicies(context));
        });
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var probeId = Guid.NewGuid();

            await harness.Bus.Publish(new SearchEndpointPolicyProbe(probeId));

            Assert.True(await harness.Published.Any<SearchEndpointPolicyResult>(published =>
                published.Context.Message.ProbeId == probeId));
            var results = await CollectAsync(
                harness.Published.SelectAsync<SearchEndpointPolicyResult>(published =>
                    published.Context.Message.ProbeId == probeId));
            Assert.Equal(2, provider.GetRequiredService<SearchEndpointPolicyProbeState>().Attempts);
            Assert.Single(results);
            Assert.False(await harness.Published.Any<Fault<SearchEndpointPolicyProbe>>(published =>
                published.Context.Message.Message.ProbeId == probeId));
        }
        finally
        {
            await harness.Stop();
        }
    }

    private static ProductPublished Published(long version, string name) => new(
        MessageIdentity.Create(ProductId, $"published:{version}"),
        CorrelationId,
        ProductId,
        version,
        OccurredAtUtc.AddMinutes(version),
        Snapshot(name, "Published"));

    private static ProductChanged Changed(long version, string name) => new(
        MessageIdentity.Create(ProductId, $"changed:{version}"),
        CorrelationId,
        ProductId,
        version,
        OccurredAtUtc.AddMinutes(version),
        Snapshot(name, "Published"));

    private static ProductUnpublished Unpublished(long version) => new(
        MessageIdentity.Create(ProductId, $"unpublished:{version}"),
        CorrelationId,
        ProductId,
        version,
        OccurredAtUtc.AddMinutes(version),
        Snapshot("Unpublished", "Unpublished"));

    private static ProductArchived Archived(long version) => new(
        MessageIdentity.Create(ProductId, $"archived:{version}"),
        CorrelationId,
        ProductId,
        version,
        OccurredAtUtc.AddMinutes(version),
        Snapshot("Archived", "Archived"));

    private static ProductCatalogSnapshot Snapshot(string name, string lifecycle)
    {
        var primaryCategoryId = Guid.Parse("60000000-0000-0000-0000-000000000032");
        return new ProductCatalogSnapshot(
            ProductId,
            name,
            "All-terrain running shoe",
            lifecycle,
            IsActive: true,
            new ProductBrandSnapshot(
                Guid.Parse("60000000-0000-0000-0000-000000000033"),
                "Acme",
                IsActive: true),
            [new ProductCategorySnapshot(primaryCategoryId, "Footwear", null, true, 0)],
            primaryCategoryId,
            [],
            [],
            Guid.Parse("60000000-0000-0000-0000-000000000034"),
            [
                Variant(
                    "60000000-0000-0000-0000-000000000034",
                    "TRAIL-RUNNER",
                    isActive: true,
                    price: 20m),
                Variant(
                    "60000000-0000-0000-0000-000000000035",
                    "INACTIVE-LOW",
                    isActive: false,
                    price: 10m)
            ],
            []);
    }

    private static ProductVariantSnapshot Variant(
        string variantId,
        string sku,
        bool isActive,
        decimal price) => new(
        Guid.Parse(variantId),
        sku,
        isActive,
        [],
        new BasePriceSnapshot(
            Guid.NewGuid(),
            price,
            "USD",
            OccurredAtUtc,
            null),
        []);

    private static async Task<List<T>> CollectAsync<T>(IAsyncEnumerable<T> source)
    {
        var items = new List<T>();
        await foreach (var item in source)
            items.Add(item);
        return items;
    }

    private sealed class SearchCatalogFixture : IAsyncDisposable
    {
        private readonly ServiceProvider _services;

        public SearchCatalogFixture()
        {
            var services = new ServiceCollection();
            services.AddSingleton<IProductSearchIndex, InMemoryProductSearchIndex>();
            services.AddMassTransitTestHarness(config =>
            {
                config.AddProductCatalogSearchConsumers();
                config.AddConfigureEndpointsCallback((context, _, endpoint) =>
                    endpoint.UseProductCatalogSearchEndpointPolicies(context));
            });
            _services = services.BuildServiceProvider(validateScopes: true);
            Harness = _services.GetRequiredService<ITestHarness>();
            Harness.Start().GetAwaiter().GetResult();
        }

        private ITestHarness Harness { get; }

        public async Task PublishAsync<T>(T message)
            where T : class
        {
            var deliveryId = Guid.NewGuid();
            await Harness.Bus.Publish(message, context => context.ConversationId = deliveryId);
            Assert.True(await Harness.Consumed.Any<T>(
                context => context.Context.ConversationId == deliveryId));
        }

        public Task<IReadOnlyCollection<SearchProduct>> DocumentsAsync() =>
            _services.GetRequiredService<IProductSearchIndex>().SearchAsync(
                new ProductSearch(null, null, null, null, null, null));

        public Task IndexManuallyAsync(string name) =>
            _services.GetRequiredService<IProductSearchIndex>().IndexAsync(new SearchProduct(
                ProductId,
                name,
                "Manual Search projection replacement",
                "Manual category",
                "Manual brand",
                15m,
                4m,
                true));

        public async ValueTask DisposeAsync()
        {
            await Harness.Stop();
            await _services.DisposeAsync();
        }
    }

    private sealed record SearchEndpointPolicyProbe(Guid ProbeId);

    private sealed record SearchEndpointPolicyResult(Guid ProbeId);

    private sealed class SearchEndpointPolicyProbeState
    {
        public int Attempts;
    }

    private sealed class SearchEndpointPolicyProbeConsumer(SearchEndpointPolicyProbeState state)
        : IConsumer<SearchEndpointPolicyProbe>
    {
        public async Task Consume(ConsumeContext<SearchEndpointPolicyProbe> context)
        {
            var attempt = Interlocked.Increment(ref state.Attempts);
            await context.Publish(
                new SearchEndpointPolicyResult(context.Message.ProbeId),
                context.CancellationToken);
            if (attempt == 1)
                throw new TimeoutException("Transient Search endpoint policy probe failure.");
        }
    }
}
