# Product Catalog Management Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Productionize `ESoft.Products` as the authoritative Product/Variant/SKU and base-price service with durable persistence, administrative lifecycle management, public V2 contracts, reliable events, and an Inventory-owned availability projection.

**Architecture:** Retain the existing Domain/Application/Infrastructure/API boundaries. Use a Product aggregate for catalog consistency, separate Brand and Category aggregates, EF Core/SQL Server persistence, MassTransit transactional outbox/inbox, public V2 plus V1 compatibility APIs, and an independently updated availability projection sourced from Inventory events.

**Tech Stack:** .NET 8 service projects, ASP.NET Core, EF Core 9.0.4, SQL Server, MassTransit 8.4.0, RabbitMQ, xUnit, `WebApplicationFactory`, SQLite in-memory integration tests

## Global Constraints

- `ESoft.Products` owns Product, Variant, immutable global SKU identity, Brand, Category, image metadata, and effective-dated base price.
- `ESoft.Inventory` owns stock; Products only consumes versioned availability events and never writes Inventory data.
- `ESoft.Promotions` owns discount decisions and never changes catalog base prices.
- SKU is trimmed, uppercased, globally unique case-insensitively, immutable, and never reused.
- Product lifecycle is `Draft -> Published -> Unpublished -> Archived`; `Archived` is terminal.
- Public APIs expose only Published Products and active Variants.
- Unknown or stale availability is not sellable; checkout still revalidates with Inventory.
- A Product without option definitions has exactly one default Variant.
- Price periods cannot overlap and use explicit ISO currency and UTC effective timestamps.
- Breaking public contract changes go to V2; V1 remains a temporary default-Variant compatibility view.
- Administrative routes require `EsoftPolicies.CatalogManage` and optimistic concurrency.
- All writes that publish events use the Products database transaction and MassTransit outbox.
- Do not implement reviews, ratings, promotion calculation, inventory writes, full-text search, media binary storage, editorial approval, currency conversion, or multi-market price lists.

## Planned file structure

### Domain

- `ESoft.Products/ESoft.Products.Domain/Product.cs`: Product aggregate, lifecycle and publishability.
- `ESoft.Products/ESoft.Products.Domain/ProductVariant.cs`: Variant, SKU, options, base-price timeline.
- `ESoft.Products/ESoft.Products.Domain/CatalogTaxonomy.cs`: Brand and Category aggregates.
- `ESoft.Products/ESoft.Products.Domain/CatalogMedia.cs`: Product/Variant image metadata.
- `ESoft.Products/ESoft.Products.Domain/CatalogErrors.cs`: typed domain conflicts and validation result.
- `ESoft.Products/ESoft.Products.Domain/IProductRepository.cs`: Product persistence abstraction.
- `ESoft.Products/ESoft.Products.Domain/ICatalogTaxonomyRepository.cs`: Brand/Category persistence abstractions.

### Application

- `ESoft.Products/ESoft.Products.Application/Products/ProductCommands.cs`: command/request records.
- `ESoft.Products/ESoft.Products.Application/Products/ProductCommandHandlers.cs`: Product mutation handlers.
- `ESoft.Products/ESoft.Products.Application/Products/ProductQueries.cs`: public/admin query services and DTOs.
- `ESoft.Products/ESoft.Products.Application/Taxonomy/TaxonomyCommands.cs`: Brand/Category commands and handlers.
- `ESoft.Products/ESoft.Products.Application/Availability/AvailabilityProjectionService.cs`: ordered idempotent projection application.
- `ESoft.Products/ESoft.Products.Application/ICatalogUnitOfWork.cs`: atomic persistence boundary.
- `ESoft.Products/ESoft.Products.Application/ICatalogAuditWriter.cs`: audit abstraction.
- `ESoft.Products/ESoft.Products.Application/ICatalogIntegrationEventPublisher.cs`: application-owned event publishing port.

### Infrastructure

- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/ProductsDbContext.cs`: EF model and MassTransit inbox/outbox.
- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/ProductConfigurations.cs`: Product-related mappings and constraints.
- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/TaxonomyConfigurations.cs`: Brand/Category mappings.
- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/EfProductRepository.cs`: aggregate repository.
- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/EfCatalogTaxonomyRepository.cs`: Brand/Category repositories.
- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/EfCatalogUnitOfWork.cs`: transactional save.
- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/CatalogSeeder.cs`: idempotent development seed.
- `ESoft.Products/ESoft.Products.Infrastructure/Persistence/Migrations/*`: Products schema.
- `ESoft.Products/ESoft.Products.Infrastructure/Availability/VariantAvailabilityProjection.cs`: Inventory-owned availability read row.
- `ESoft.Products/ESoft.Products.Infrastructure/Auditing/CatalogAuditRecord.cs`: append-only audit row.
- `ESoft.Products/ESoft.Products.Infrastructure/Messaging/CatalogIntegrationEventPublisher.cs`: contract mapping through bus outbox.
- `ESoft.Products/ESoft.Products.Infrastructure/Messaging/VariantAvailabilityChangedConsumer.cs`: Inventory projection consumer.
- `ESoft.Products/ESoft.Products.Infrastructure/Auditing/EfCatalogAuditWriter.cs`: append-only audit records.

### Contracts and APIs

- `ESoft.Contracts/Products/V1/Events/*.cs`: Product lifecycle/change contracts.
- `ESoft.Contracts/Inventory/V1/Events/VariantAvailabilityChanged.cs`: Inventory-owned availability contract.
- `ESoft.Products/ESoft.Products.API/Contracts/V2/ProductContracts.cs`: Variant-aware public responses.
- `ESoft.Products/ESoft.Products.API/Contracts/V1/ProductContracts.cs`: retained legacy responses.
- `ESoft.Products/ESoft.Products.API/Contracts/Admin/CatalogAdminContracts.cs`: admin requests/responses.
- `ESoft.Products/ESoft.Products.API/Controllers/ProductsV2Controller.cs`: public V2 routes.
- `ESoft.Products/ESoft.Products.API/Controllers/ProductsController.cs`: V1 compatibility routes.
- `ESoft.Products/ESoft.Products.API/Controllers/AdminProductsController.cs`: Product commands.
- `ESoft.Products/ESoft.Products.API/Controllers/AdminTaxonomyController.cs`: Brand/Category commands.
- `ESoft.Products/ESoft.Products.API/Program.cs`: database, health, security, MassTransit and DI registration.

### Supporting services and tests

- `ESoft.Inventory/ESoft.Inventory.Worker/Domain/InventoryReservation.cs`: expose availability version after stock changes.
- `ESoft.Inventory/ESoft.Inventory.Worker/Consumers/*.cs`: publish availability changes after reserve/release.
- `ESoft.Search/ESoft.Search.Infrastructure/ProductCatalogEventConsumers.cs`: idempotent Product event projection.
- `tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj`: isolated Feature 1 suite.
- `tests/ESoft.Feature1.Tests/ProductFixture.cs`: deterministic Product/Variant builders shared by Feature 1 tests.
- `tests/ESoft.Feature1.Tests/ProductDomainTests.cs`: aggregate invariants.
- `tests/ESoft.Feature1.Tests/CatalogPersistenceTests.cs`: EF constraints and concurrency.
- `tests/ESoft.Feature1.Tests/CatalogAdminApiTests.cs`: authorization and commands.
- `tests/ESoft.Feature1.Tests/PublicCatalogApiTests.cs`: V1/V2 public behavior.
- `tests/ESoft.Feature1.Tests/CatalogMessagingTests.cs`: outbox and projections.
- `tests/ESoft.Feature1.Tests/ProductCatalogEndToEndTests.cs`: complete smoke workflow.

---

### Task 1: Establish the Feature 1 test project and Product lifecycle

**Files:**
- Create: `tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj`
- Create: `tests/ESoft.Feature1.Tests/ProductFixture.cs`
- Create: `tests/ESoft.Feature1.Tests/ProductDomainTests.cs`
- Modify: `ESoft.Solution.sln`
- Modify: `ESoft.Products/ESoft.Products.Domain/Product.cs`
- Create: `ESoft.Products/ESoft.Products.Domain/CatalogErrors.cs`

**Interfaces:**
- Produces: `ProductLifecycle`, `PublishabilityViolation`, `CatalogValidationException`, `Product.Publish(DateTimeOffset)`, `Product.Unpublish(DateTimeOffset)`, `Product.Archive(DateTimeOffset)`.
- Consumed by: Tasks 2–8.

- [ ] **Step 1: Create the Feature 1 test project**

Create an xUnit project targeting `net9.0` with project references to Products Domain, Application, Infrastructure, API, Contracts, Inventory Worker, and Search Infrastructure. Use the same test package versions as `tests/ESoft.P1.Tests/ESoft.P1.Tests.csproj`, plus `Microsoft.EntityFrameworkCore.Sqlite` version `9.0.4`.

Add it to the solution:

```powershell
dotnet sln ESoft.Solution.sln add tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj
```

Create `ProductFixture` with fixed `Now`, factory methods `Draft()`, `Publishable()`, `PublishableWithoutOptions()`, `DraftWithOptions(params string[])`, and `Variant(string, params (string Key, string Value)[])`. All generated IDs must be deterministic constants so failures are reproducible.

- [ ] **Step 2: Write failing lifecycle and publishability tests**

Add tests with these names and assertions:

```csharp
[Fact]
public void NewProductStartsAsDraft() =>
    Assert.Equal(ProductLifecycle.Draft, ProductFixture.Draft().Lifecycle);

[Fact]
public void PublishedProductCanBeUnpublishedAndRepublished()
{
    var product = ProductFixture.Publishable();
    product.Publish(ProductFixture.Now);
    product.Unpublish(ProductFixture.Now.AddMinutes(1));
    product.Publish(ProductFixture.Now.AddMinutes(2));
    Assert.Equal(ProductLifecycle.Published, product.Lifecycle);
}

[Fact]
public void ArchivedProductIsTerminal()
{
    var product = ProductFixture.Draft();
    product.Archive(ProductFixture.Now);
    Assert.Throws<CatalogConflictException>(() => product.Publish(ProductFixture.Now));
}

[Fact]
public void PublishReturnsAllViolationsForIncompleteDraft()
{
    var exception = Assert.Throws<CatalogValidationException>(
        () => ProductFixture.Draft().Publish(ProductFixture.Now));
    Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_BRAND_REQUIRED");
    Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_PRIMARY_CATEGORY_REQUIRED");
    Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_IMAGE_REQUIRED");
    Assert.Contains(exception.Violations, x => x.Code == "PRODUCT_ACTIVE_VARIANT_REQUIRED");
}
```

- [ ] **Step 3: Run the tests and verify failure**

Run:

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "NewProductStartsAsDraft|PublishedProductCanBeUnpublishedAndRepublished|ArchivedProductIsTerminal|PublishReturnsAllViolationsForIncompleteDraft"
```

Expected: compilation fails because lifecycle types and methods do not exist.

- [ ] **Step 4: Implement lifecycle types and transitions**

Implement these exact public shapes:

```csharp
public enum ProductLifecycle { Draft, Published, Unpublished, Archived }
public sealed record PublishabilityViolation(string Code, string Message);

public sealed class CatalogValidationException(IReadOnlyCollection<PublishabilityViolation> violations)
    : InvalidOperationException("Catalog validation failed.")
{
    public IReadOnlyCollection<PublishabilityViolation> Violations { get; } = violations;
}

public sealed class CatalogConflictException(string code, string message)
    : InvalidOperationException(message)
{
    public string Code { get; } = code;
}
```

Add `Lifecycle`, `CreatedAtUtc`, `UpdatedAtUtc`, `PublishedAtUtc`, `Version`, and transition methods to Product. `Publish` calls one validator that accumulates violations. `Archive` accepts only Draft or Unpublished; Archived rejects all mutations.

- [ ] **Step 5: Run the focused tests**

Run the Step 3 command. Expected: four tests pass.

- [ ] **Step 6: Commit the lifecycle slice**

```powershell
git add tests/ESoft.Feature1.Tests ESoft.Products/ESoft.Products.Domain ESoft.Solution.sln
git commit -m "feat(products): add catalog lifecycle foundation"
```

### Task 2: Model Variant options, immutable SKU, prices, taxonomy and images

**Files:**
- Create: `ESoft.Products/ESoft.Products.Domain/ProductVariant.cs`
- Create: `ESoft.Products/ESoft.Products.Domain/CatalogTaxonomy.cs`
- Create: `ESoft.Products/ESoft.Products.Domain/CatalogMedia.cs`
- Modify: `ESoft.Products/ESoft.Products.Domain/Product.cs`
- Create: `ESoft.Products/ESoft.Products.Domain/IProductRepository.cs`
- Create: `ESoft.Products/ESoft.Products.Domain/ICatalogTaxonomyRepository.cs`
- Modify: `tests/ESoft.Feature1.Tests/ProductDomainTests.cs`
- Modify: `tests/ESoft.P5.Tests/CommercePrimitiveTests.cs`

**Interfaces:**
- Produces: `Sku`, `ProductVariant`, `ProductOptionDefinition`, `VariantOptionValue`, `CatalogPrice`, `CatalogImage`, `Brand`, `Category`, repository interfaces.
- Consumed by: all later tasks.

- [ ] **Step 1: Write failing SKU and option-combination tests**

```csharp
[Fact]
public void SkuIsNormalizedAndImmutable()
{
    var variant = ProductFixture.Variant(" sku-001 ");
    Assert.Equal("SKU-001", variant.Sku.Value);
    Assert.DoesNotContain(typeof(ProductVariant).GetMethods(), x => x.Name == "ChangeSku");
}

[Fact]
public void ProductRejectsDuplicateOptionCombination()
{
    var product = ProductFixture.DraftWithOptions("Color", "Size");
    product.AddVariant(ProductFixture.Variant("RED-S-1", ("Color", "Red"), ("Size", "S")));
    Assert.Throws<CatalogConflictException>(() =>
        product.AddVariant(ProductFixture.Variant("RED-S-2", ("Color", "Red"), ("Size", "S"))));
}

[Fact]
public void ProductWithoutOptionsRequiresExactlyOneVariantWhenPublished()
{
    var product = ProductFixture.PublishableWithoutOptions();
    product.AddVariant(ProductFixture.Variant("SECOND"));
    var error = Assert.Throws<CatalogValidationException>(() => product.Publish(ProductFixture.Now));
    Assert.Contains(error.Violations, x => x.Code == "PRODUCT_DEFAULT_VARIANT_COUNT_INVALID");
}
```

- [ ] **Step 2: Write failing price, taxonomy and image tests**

Cover:

```csharp
[Fact] public void VariantRejectsOverlappingPricePeriods();
[Fact] public void EffectivePriceReturnsStablePriceVersion();
[Fact] public void CategoryRejectsAncestorCycle();
[Fact] public void PublishedProductRequiresActivePrimaryCategoryAndBrand();
[Fact] public void VariantGalleryFallsBackToProductGallery();
[Fact] public void ImageOrderIsDeterministic();
```

Each test must assert the documented error code or exact returned ordering/version.

- [ ] **Step 3: Run domain tests and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~ProductDomainTests"
```

Expected: compilation failures for the new domain types and methods.

- [ ] **Step 4: Implement domain entities and invariants**

Use these key signatures:

```csharp
public readonly record struct Sku(string Value);
public sealed record ProductOptionDefinition(Guid Id, string Key, string DisplayName, int DisplayOrder);
public sealed record VariantOptionValue(Guid OptionDefinitionId, string Value);
public sealed record CatalogImage(Guid Id, string AssetUri, string AltText, int DisplayOrder,
    string? ContentType = null, int? Width = null, int? Height = null);
public sealed record CatalogPrice(Guid Id, Money UnitPrice,
    DateTimeOffset EffectiveFromUtc, DateTimeOffset? EffectiveToUtc = null);

public sealed class ProductVariant
{
    public Guid Id { get; }
    public Sku Sku { get; }
    public bool IsActive { get; private set; }
    public string OptionCombinationFingerprint { get; }
    public IReadOnlyCollection<VariantOptionValue> OptionValues { get; }
    public IReadOnlyCollection<CatalogPrice> Prices { get; }
    public IReadOnlyCollection<CatalogImage> Images { get; }
    public CatalogPrice EffectivePrice(DateTimeOffset atUtc);
}
```

The fingerprint is deterministic from sorted option-definition IDs and normalized values. Product validates option completeness, duplicate fingerprints, explicit `DefaultVariantId`, category membership, and Product/Variant image fallback.

- [ ] **Step 5: Extract repository interfaces from the old monolithic file**

Define:

```csharp
public interface IProductRepository
{
    Task<Product?> GetAsync(Guid id, bool forUpdate, CancellationToken cancellationToken);
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(string normalizedSku, Guid? excludingVariantId, CancellationToken cancellationToken);
}

public interface ICatalogTaxonomyRepository
{
    Task<Brand?> GetBrandAsync(Guid id, CancellationToken cancellationToken);
    Task<Category?> GetCategoryAsync(Guid id, CancellationToken cancellationToken);
    Task AddBrandAsync(Brand brand, CancellationToken cancellationToken);
    Task AddCategoryAsync(Category category, CancellationToken cancellationToken);
}
```

- [ ] **Step 6: Run domain and existing P5 tests**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~ProductDomainTests"
dotnet test tests/ESoft.P5.Tests/ESoft.P5.Tests.csproj --filter "FullyQualifiedName~CommercePrimitiveTests"
```

Expected: all selected tests pass; update P5 fixtures only for constructor/API changes without weakening their assertions.

- [ ] **Step 7: Commit domain modeling**

```powershell
git add ESoft.Products/ESoft.Products.Domain tests/ESoft.Feature1.Tests/ProductDomainTests.cs tests/ESoft.P5.Tests/CommercePrimitiveTests.cs
git commit -m "feat(products): model variants taxonomy pricing and media"
```

### Task 3: Add Products-owned EF Core persistence and concurrency

**Files:**
- Modify: `ESoft.Products/ESoft.Products.Infrastructure/ESoft.Products.Infrastructure.csproj`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/ProductsDbContext.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/ProductConfigurations.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/TaxonomyConfigurations.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/EfProductRepository.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/EfCatalogTaxonomyRepository.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/EfCatalogUnitOfWork.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/ProductsDbContextFactory.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/CatalogSeeder.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Availability/VariantAvailabilityProjection.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Auditing/CatalogAuditRecord.cs`
- Delete: `ESoft.Products/ESoft.Products.Infrastructure/InMemoryProductRepository.cs`
- Create: `tests/ESoft.Feature1.Tests/CatalogPersistenceTests.cs`

**Interfaces:**
- Produces: `ProductsDbContext`, EF repositories, `ICatalogUnitOfWork`, SQL constraints, idempotent seeder.
- Consumed by: Tasks 4–8.

- [ ] **Step 1: Add persistence dependencies**

Add package references matching existing infrastructure projects:

```xml
<PackageReference Include="MassTransit" Version="8.4.0" />
<PackageReference Include="MassTransit.EntityFrameworkCore" Version="8.4.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="9.0.4" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.4"><PrivateAssets>all</PrivateAssets></PackageReference>
```

Add references to Products Application and `ESoft.Contracts`.

- [ ] **Step 2: Write failing persistence tests**

Implement tests using one open SQLite in-memory connection:

```csharp
[Fact] public async Task ProductGraphSurvivesNewDbContext();
[Fact] public async Task NormalizedSkuIsGloballyUnique();
[Fact] public async Task StaleProductVersionThrowsDbUpdateConcurrencyException();
[Fact] public async Task BrandNameIsUniqueCaseInsensitively();
[Fact] public async Task CategoryNameIsUniqueWithinParent();
[Fact] public async Task SeederIsIdempotentAndCreatesExplicitDefaultVariants();
```

- [ ] **Step 3: Run tests and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~CatalogPersistenceTests"
```

Expected: compilation fails because `ProductsDbContext` does not exist.

- [ ] **Step 4: Implement the DbContext and mappings**

Use:

```csharp
public sealed class ProductsDbContext(DbContextOptions<ProductsDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> Variants => Set<ProductVariant>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<VariantAvailabilityProjection> VariantAvailability => Set<VariantAvailabilityProjection>();
    public DbSet<CatalogAuditRecord> CatalogAudit => Set<CatalogAuditRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProductsDbContext).Assembly);
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
```

Map aggregate-owned collections with cascade persistence, not public setters. Add unique indexes for normalized SKU, Brand normalized name, Category parent/name, and Product/option fingerprint. Configure Product `Version` as concurrency token.

- [ ] **Step 5: Implement repositories, unit of work and seeder**

`EfCatalogUnitOfWork.SaveChangesAsync` calls `ProductsDbContext.SaveChangesAsync`. Repository update tracking relies on EF aggregate loading. Seeder checks stable Product IDs before inserting the six existing samples, each with one explicit default Variant.

- [ ] **Step 6: Generate the migration**

```powershell
dotnet ef migrations add InitialProductCatalog --project ESoft.Products/ESoft.Products.Infrastructure --startup-project ESoft.Products/ESoft.Products.API --output-dir Persistence/Migrations
```

Inspect the migration for every table/index/foreign key and confirm no automatic data loss operation exists.

- [ ] **Step 7: Run persistence tests**

Run the Step 3 command. Expected: all persistence tests pass.

- [ ] **Step 8: Commit durable persistence**

```powershell
git add ESoft.Products/ESoft.Products.Infrastructure tests/ESoft.Feature1.Tests/CatalogPersistenceTests.cs
git commit -m "feat(products): add durable catalog persistence"
```

### Task 4: Implement administrative commands, audit, authorization and Problem Details

**Files:**
- Create: `ESoft.Products/ESoft.Products.Application/Products/ProductCommands.cs`
- Create: `ESoft.Products/ESoft.Products.Application/Products/ProductCommandHandlers.cs`
- Create: `ESoft.Products/ESoft.Products.Application/Taxonomy/TaxonomyCommands.cs`
- Create: `ESoft.Products/ESoft.Products.Application/ICatalogUnitOfWork.cs`
- Create: `ESoft.Products/ESoft.Products.Application/ICatalogAuditWriter.cs`
- Create: `ESoft.Products/ESoft.Products.Application/ICatalogIntegrationEventPublisher.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Auditing/EfCatalogAuditWriter.cs`
- Create: `ESoft.Products/ESoft.Products.API/Contracts/Admin/CatalogAdminContracts.cs`
- Create: `ESoft.Products/ESoft.Products.API/Controllers/AdminProductsController.cs`
- Create: `ESoft.Products/ESoft.Products.API/Controllers/AdminTaxonomyController.cs`
- Modify: `ESoft.Products/ESoft.Products.API/Program.cs`
- Create: `tests/ESoft.Feature1.Tests/CatalogAdminApiTests.cs`

**Interfaces:**
- Produces: authenticated admin mutation API and application handlers.
- Consumed by: end-to-end Task 9.

- [ ] **Step 1: Write failing authorization and command tests**

Cover these exact behaviors:

```csharp
[Theory]
[InlineData("Administrator", HttpStatusCode.Created)]
[InlineData("Customer", HttpStatusCode.Forbidden)]
[InlineData("Support", HttpStatusCode.Forbidden)]
public async Task CreateProductRequiresCatalogManage(string role, HttpStatusCode expected);

[Fact] public async Task PublishIncompleteProductReturns422WithAllViolationCodes();
[Fact] public async Task StaleIfMatchReturns409WithCurrentVersion();
[Fact] public async Task DuplicateGlobalSkuReturns409();
[Fact] public async Task LifecycleAndPriceMutationWritesAuditRecord();
```

- [ ] **Step 2: Run admin tests and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~CatalogAdminApiTests"
```

Expected: admin routes return `404` or do not compile.

- [ ] **Step 3: Implement application command contracts**

Use immutable records with expected versions:

```csharp
public sealed record CreateProductCommand(string Name, string Description, Guid? BrandId);
public sealed record UpdateProductCommand(Guid ProductId, long ExpectedVersion,
    string Name, string Description, Guid BrandId,
    IReadOnlyCollection<Guid> CategoryIds, Guid PrimaryCategoryId,
    IReadOnlyDictionary<string, string> Attributes);
public sealed record AddVariantCommand(Guid ProductId, long ExpectedVersion, string Sku,
    IReadOnlyDictionary<Guid, string> OptionValues, bool IsDefault);
public sealed record ScheduleBasePriceCommand(Guid ProductId, Guid VariantId, long ExpectedVersion,
    Guid PriceVersion, decimal Amount, string Currency,
    DateTimeOffset EffectiveFromUtc, DateTimeOffset? EffectiveToUtc);
public sealed record ChangeProductLifecycleCommand(Guid ProductId, long ExpectedVersion,
    ProductLifecycle Target, DateTimeOffset OccurredAtUtc);

public interface ICatalogIntegrationEventPublisher
{
    Task ProductChangedAsync(Product product, Guid correlationId, CancellationToken cancellationToken);
    Task LifecycleChangedAsync(Product product, Guid correlationId, CancellationToken cancellationToken);
    Task BasePriceChangedAsync(Product product, ProductVariant variant, CatalogPrice price,
        Guid correlationId, CancellationToken cancellationToken);
}
```

Handlers load aggregate for update, validate SKU globally, execute one domain operation, append audit, publish through `ICatalogIntegrationEventPublisher`, and save once. Register a `NullCatalogIntegrationEventPublisher` in Task 4 so command behavior is testable before Task 6 replaces it with the MassTransit implementation; the null implementation performs no external write and is removed in Task 6.

- [ ] **Step 4: Implement admin contracts and controllers**

Use `/api/v1/admin/catalog/products` plus nested Variant/price/image/lifecycle commands and `/api/v1/admin/catalog/brands|categories`. Apply:

```csharp
[Authorize(Policy = EsoftPolicies.CatalogManage)]
```

Map `CatalogValidationException` to `422`, `CatalogConflictException`/concurrency to `409`, missing aggregates to `404`, and unexpected errors through existing centralized Problem Details.

- [ ] **Step 5: Register database, security, health and services**

Replace singleton in-memory registration with SQL Server `ProductsDbContext`, repository/unit-of-work/audit services, security foundation, and `AddDbContextCheck<ProductsDbContext>("products-db", tags: ["ready"])`. Do not run migrations automatically.

- [ ] **Step 6: Run admin tests**

Run the Step 2 command. Expected: all admin tests pass.

- [ ] **Step 7: Commit administrative catalog management**

```powershell
git add ESoft.Products/ESoft.Products.Application ESoft.Products/ESoft.Products.API ESoft.Products/ESoft.Products.Infrastructure/Auditing tests/ESoft.Feature1.Tests/CatalogAdminApiTests.cs
git commit -m "feat(products): add authorized catalog administration"
```

### Task 5: Add Variant-aware public V2 and explicit V1 compatibility

**Files:**
- Create: `ESoft.Products/ESoft.Products.Application/Products/ProductQueries.cs`
- Create: `ESoft.Products/ESoft.Products.API/Contracts/V2/ProductContracts.cs`
- Modify: `ESoft.Products/ESoft.Products.API/Contracts/V1/ProductContracts.cs`
- Create: `ESoft.Products/ESoft.Products.API/Controllers/ProductsV2Controller.cs`
- Modify: `ESoft.Products/ESoft.Products.API/Controllers/ProductsController.cs`
- Delete: `ESoft.Products/ESoft.Products.Application/ProductCatalogService.cs`
- Create: `tests/ESoft.Feature1.Tests/PublicCatalogApiTests.cs`
- Modify: `tests/ESoft.P1.Tests/ProductsApiTests.cs`

**Interfaces:**
- Produces: Published-only public queries, V2 Variant contracts, V1 default-Variant adapter.
- Consumed by: Orders quote provider and end-to-end Task 9.

- [ ] **Step 1: Write failing public contract tests**

```csharp
[Fact] public async Task V2ListReturnsOnlyPublishedProductsWithBoundedPagination();
[Fact] public async Task V2DetailContainsVariantsOptionsPricesImagesAndAvailabilityAsOf();
[Fact] public async Task DraftUnpublishedAndArchivedProductsReturn404Publicly();
[Fact] public async Task UnknownOrStaleAvailabilityIsNotSellable();
[Fact] public async Task V1UsesExplicitDefaultVariantForSkuPriceAndCurrency();
[Fact] public async Task QuoteReturnsProductVariantSkuPriceVersionCurrencyAndTimestamp();
```

- [ ] **Step 2: Run public API tests and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~PublicCatalogApiTests"
```

Expected: V2 routes return `404` and V1 cannot represent multi-Variant Products correctly.

- [ ] **Step 3: Implement query DTOs and service**

Define `PublicProductQueryService` methods:

```csharp
Task<PagedResult<PublicProductSummary>> ListAsync(
    int page, int pageSize, Guid? categoryId, Guid? brandId,
    DateTimeOffset atUtc, CancellationToken cancellationToken);
Task<PublicProductDetail?> GetAsync(Guid productId, DateTimeOffset atUtc, CancellationToken cancellationToken);
Task<ProductQuote?> QuoteAsync(Guid productId, Guid variantId, DateTimeOffset atUtc, CancellationToken cancellationToken);
```

Clamp `pageSize` to `1..100`. Compute sellability using lifecycle, Variant active state, effective price, projection state, and configured staleness threshold.

- [ ] **Step 4: Implement V2 contracts and controller**

V2 Variant response must contain:

```csharp
public sealed record ProductVariantResponse(
    Guid Id, string Sku, bool IsActive,
    IReadOnlyDictionary<string, string> Options,
    decimal UnitPrice, string Currency, Guid PriceVersion,
    string Availability, DateTimeOffset? AvailabilityAsOfUtc,
    bool IsSellable, IReadOnlyCollection<CatalogImageResponse> Images);
```

Include Product categories, Brand, attributes, option definitions, `DefaultVariantId`, and Product gallery in detail responses.

- [ ] **Step 5: Implement the V1 compatibility mapper**

Keep existing V1 route names and response fields. Resolve legacy `Sku`, `Price`, and `Currency` from `DefaultVariantId`, never from collection order. Add deprecation response headers and OpenAPI metadata.

- [ ] **Step 6: Run public, P1 and P5 quote tests**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~PublicCatalogApiTests"
dotnet test tests/ESoft.P1.Tests/ESoft.P1.Tests.csproj --filter "FullyQualifiedName~ProductsApiTests"
dotnet test tests/ESoft.P5.Tests/ESoft.P5.Tests.csproj
```

Expected: all selected suites pass.

- [ ] **Step 7: Commit public catalog contracts**

```powershell
git add ESoft.Products/ESoft.Products.Application ESoft.Products/ESoft.Products.API tests/ESoft.Feature1.Tests/PublicCatalogApiTests.cs tests/ESoft.P1.Tests/ProductsApiTests.cs
git commit -m "feat(products): add variant-aware public catalog v2"
```

### Task 6: Publish versioned catalog events through the transactional outbox

**Files:**
- Create: `ESoft.Contracts/Products/V1/Events/ProductPublished.cs`
- Create: `ESoft.Contracts/Products/V1/Events/ProductChanged.cs`
- Create: `ESoft.Contracts/Products/V1/Events/ProductUnpublished.cs`
- Create: `ESoft.Contracts/Products/V1/Events/ProductArchived.cs`
- Create: `ESoft.Contracts/Products/V1/Events/VariantChanged.cs`
- Create: `ESoft.Contracts/Products/V1/Events/VariantBasePriceChanged.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Messaging/CatalogIntegrationEventPublisher.cs`
- Modify: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/ProductsDbContext.cs`
- Modify: `ESoft.Products/ESoft.Products.API/Program.cs`
- Create: `tests/ESoft.Feature1.Tests/CatalogMessagingTests.cs`

**Interfaces:**
- Produces: versioned Products V1 integration contracts and atomic outbox publication.
- Consumed by: Search in Task 8 and any future catalog consumers.

- [ ] **Step 1: Write failing event identity and outbox tests**

```csharp
[Fact] public void ProductPublishedCarriesMessageAggregateAndCorrelationIdentity();
[Fact] public async Task PublishingProductCommitsProductAuditAndOutboxAtomically();
[Fact] public async Task DuplicateCommandDoesNotCreateDuplicateCatalogEvent();
[Fact] public void ProductChangedSnapshotContainsStableProductAndVariantIdentifiers();
```

- [ ] **Step 2: Run messaging tests and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~CatalogMessagingTests"
```

Expected: Products event contracts and outbox registration do not exist.

- [ ] **Step 3: Define versioned contracts**

Every contract includes:

```csharp
Guid MessageId,
Guid CorrelationId,
Guid ProductId,
long AggregateVersion,
DateTimeOffset OccurredAtUtc
```

Snapshot-bearing events include lifecycle, Brand, categories, attributes, default Variant, Variant IDs/SKUs/options, current base-price version/amount/currency, and image metadata required by Search. Do not expose persistence entities.

- [ ] **Step 4: Register MassTransit bus outbox**

Configure:

```csharp
config.AddEntityFrameworkOutbox<ProductsDbContext>(outbox =>
{
    outbox.UseSqlServer();
    outbox.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
    outbox.UseBusOutbox();
});
```

Use the same RabbitMQ host, retry, and endpoint conventions as Orders. Add inbox/outbox entities to `ProductsDbContext` and generate a migration.

- [ ] **Step 5: Publish from application handlers before one unit-of-work save**

Replace `NullCatalogIntegrationEventPublisher` registration with `CatalogIntegrationEventPublisher`. Map domain state to contracts through `ICatalogIntegrationEventPublisher`. Use stable message IDs derived from Product ID, target aggregate version, and event type so command retries cannot produce duplicates.

- [ ] **Step 6: Run messaging tests**

Run the Step 2 command. Expected: all messaging tests pass.

- [ ] **Step 7: Commit reliable catalog events**

```powershell
git add ESoft.Contracts/Products ESoft.Products/ESoft.Products.Application ESoft.Products/ESoft.Products.Infrastructure ESoft.Products/ESoft.Products.API/Program.cs tests/ESoft.Feature1.Tests/CatalogMessagingTests.cs
git commit -m "feat(products): publish reliable catalog events"
```

### Task 7: Project authoritative Inventory availability into Products

**Files:**
- Create: `ESoft.Contracts/Inventory/V1/Events/VariantAvailabilityChanged.cs`
- Modify: `ESoft.Inventory/ESoft.Inventory.Worker/Domain/InventoryReservation.cs`
- Modify: `ESoft.Inventory/ESoft.Inventory.Worker/Infrastructure/InventoryConfigurations.cs`
- Modify: `ESoft.Inventory/ESoft.Inventory.Worker/Consumers/ReserveInventoryConsumer.cs`
- Modify: `ESoft.Inventory/ESoft.Inventory.Worker/Consumers/ReleaseInventoryConsumer.cs`
- Create: `ESoft.Products/ESoft.Products.Application/Availability/AvailabilityProjectionService.cs`
- Create: `ESoft.Products/ESoft.Products.Infrastructure/Messaging/VariantAvailabilityChangedConsumer.cs`
- Modify: `ESoft.Products/ESoft.Products.Infrastructure/Persistence/ProductsDbContext.cs`
- Modify: `ESoft.Products/ESoft.Products.API/Program.cs`
- Modify: `tests/ESoft.Feature1.Tests/CatalogMessagingTests.cs`
- Modify: `tests/ESoft.P2.Tests/PersistenceTests.cs`

**Interfaces:**
- Produces: Inventory-owned `VariantAvailabilityChanged`, ordered Products projection.
- Consumed by: public query service from Task 5 and end-to-end Task 9.

- [ ] **Step 1: Write failing availability tests**

```csharp
[Fact] public async Task InventoryPublishesAvailabilityAfterReserveAndRelease();
[Fact] public async Task ProductsAppliesOnlyHigherAvailabilityVersion();
[Fact] public async Task DuplicateAvailabilityEventIsIdempotent();
[Fact] public async Task OutOfOrderEventCannotRegressAvailability();
[Fact] public void UnknownOrStaleProjectionIsNotSellable();
```

- [ ] **Step 2: Run availability tests and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~Availability"
```

Expected: availability contract, version and consumer do not exist.

- [ ] **Step 3: Add monotonic Inventory availability version**

Persist a `long AvailabilityVersion` on `StockItem`, incremented for every on-hand or reserved-quantity mutation. Expose `AvailableToSell = OnHandQuantity - ReservedQuantity` without moving this quantity into Products.

Define the contract:

```csharp
public sealed record VariantAvailabilityChanged(
    Guid MessageId, Guid CorrelationId,
    Guid ProductId, Guid VariantId, string Sku,
    long AvailabilityVersion, bool InStock,
    DateTimeOffset OccurredAtUtc);
```

- [ ] **Step 4: Publish availability through Inventory's existing outbox**

After reserve/release succeeds, publish the new state in the same Inventory database transaction. Use stable message identity from Variant ID and AvailabilityVersion.

- [ ] **Step 5: Implement Products projection and consumer**

Use a unique row per Variant. Apply the event only when `incoming.AvailabilityVersion > stored.SourceVersion`. Store normalized SKU, `InStock|OutOfStock`, occurred/received UTC and source version. Configure MassTransit endpoint outbox/inbox and retries.

- [ ] **Step 6: Add staleness configuration**

Bind `CatalogAvailability:MaximumAge` with a default of five minutes and validate it is between one minute and one hour. Query service returns `Unknown` and `isSellable: false` when no projection exists or it is older than the threshold.

- [ ] **Step 7: Run Feature 1 and Inventory persistence tests**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~Availability"
dotnet test tests/ESoft.P2.Tests/ESoft.P2.Tests.csproj --filter "InventoryRejectsOversellAndReleaseRestoresAvailability"
```

Expected: all selected tests pass.

- [ ] **Step 8: Commit availability integration**

```powershell
git add ESoft.Contracts/Inventory ESoft.Inventory ESoft.Products tests/ESoft.Feature1.Tests/CatalogMessagingTests.cs tests/ESoft.P2.Tests/PersistenceTests.cs
git commit -m "feat(products): project authoritative inventory availability"
```

### Task 8: Synchronize Search from Product events

**Files:**
- Create: `ESoft.Search/ESoft.Search.Infrastructure/ProductCatalogEventConsumers.cs`
- Modify: `ESoft.Search/ESoft.Search.Infrastructure/ESoft.Search.Infrastructure.csproj`
- Modify: `ESoft.Search/ESoft.Search.Domain/SearchProduct.cs`
- Modify: `ESoft.Search/ESoft.Search.Infrastructure/InMemoryProductSearchIndex.cs`
- Modify: `ESoft.Search/ESoft.Search.API/ESoft.Search.API.csproj`
- Modify: `ESoft.Search/ESoft.Search.API/Program.cs`
- Modify: `tests/ESoft.Feature1.Tests/CatalogMessagingTests.cs`

**Interfaces:**
- Consumes: Products V1 lifecycle/change events from Task 6.
- Produces: idempotent Search read-model update/removal keyed by Product ID and aggregate version.

- [ ] **Step 1: Write failing Search synchronization tests**

```csharp
[Fact] public async Task ProductPublishedCreatesSearchDocument();
[Fact] public async Task ProductChangedUpdatesOnlyWhenAggregateVersionIsHigher();
[Fact] public async Task ProductUnpublishedRemovesSearchDocument();
[Fact] public async Task DuplicateProductEventIsIdempotent();
```

- [ ] **Step 2: Run Search event tests and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~Search"
```

Expected: consumer types do not exist.

- [ ] **Step 3: Extend Search document versioning**

Add `long SourceVersion` and Variant-aware price/availability summary needed by existing Search filters. Search remains a read model and stores no catalog write authority.

Add `MassTransit` and `MassTransit.RabbitMQ` version `8.4.0` to the Search API/Infrastructure project that owns registration and consumers, plus a project reference to `ESoft.Contracts`.

- [ ] **Step 4: Implement lifecycle consumers**

Published/Changed upsert only a higher aggregate version. Unpublished/Archived remove only when the event version is not older than the stored version. Register consumers with MassTransit retry and idempotent endpoint behavior.

- [ ] **Step 5: Run Search and Feature 2 scaffold tests**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~Search"
dotnet test tests/ESoft.P1.Tests/ESoft.P1.Tests.csproj
```

Expected: selected suites pass without making Search authoritative.

- [ ] **Step 6: Commit Search synchronization**

```powershell
git add ESoft.Search tests/ESoft.Feature1.Tests/CatalogMessagingTests.cs
git commit -m "feat(search): consume authoritative catalog events"
```

### Task 9: Complete end-to-end verification, configuration and documentation

**Files:**
- Create: `tests/ESoft.Feature1.Tests/ProductCatalogEndToEndTests.cs`
- Modify: `ESoft.Products/ESoft.Products.API/appsettings.json`
- Modify: `ESoft.Products/ESoft.Products.API/appsettings.Development.json`
- Modify: `ESoft.Inventory/ESoft.Inventory.Worker/appsettings.json`
- Modify: `ESoft.AppHost/Program.cs`
- Modify: `README.md`

**Interfaces:**
- Consumes: all earlier tasks.
- Produces: an executable Feature 1 workflow and release evidence.

- [ ] **Step 1: Write the failing end-to-end smoke test**

Implement this workflow with deterministic IDs and timestamps:

```text
authenticate as Administrator
create Brand and Category
create Product draft
add gallery, option definitions and two Variants
schedule base prices
publish Product
verify public V2 reports availability Unknown and not sellable
apply Inventory availability version 1 for one Variant
verify that Variant becomes sellable
change future base price and verify price-version event
unpublish Product
verify public detail is 404 and Search document is removed
```

- [ ] **Step 2: Run the smoke test and verify failure**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj --filter "FullyQualifiedName~ProductCatalogEndToEndTests"
```

Expected: failure at the first incomplete integration point.

- [ ] **Step 3: Complete configuration and repeatable local setup**

Add required `ConnectionStrings:Products`, RabbitMQ settings, availability maximum age, readiness checks, and development seed opt-in. Keep secrets out of source-controlled settings. Ensure Products starts independently without AppHost.

- [ ] **Step 4: Document API compatibility and ownership**

Document public V2, V1 deprecation, admin authorization, migration commands, seed command, Inventory event ownership, Search rebuild behavior, and the rule that no consumer reads Products tables.

- [ ] **Step 5: Run focused Feature 1 suite**

```powershell
dotnet test tests/ESoft.Feature1.Tests/ESoft.Feature1.Tests.csproj
```

Expected: all Feature 1 tests pass with zero failures.

- [ ] **Step 6: Run affected prerequisite suites**

```powershell
dotnet test tests/ESoft.P1.Tests/ESoft.P1.Tests.csproj
dotnet test tests/ESoft.P2.Tests/ESoft.P2.Tests.csproj
dotnet test tests/ESoft.P3.Tests/ESoft.P3.Tests.csproj
dotnet test tests/ESoft.P4.Tests/ESoft.P4.Tests.csproj
dotnet test tests/ESoft.P5.Tests/ESoft.P5.Tests.csproj
dotnet test tests/ESoft.P6.Tests/ESoft.P6.Tests.csproj
dotnet test tests/ESoft.P7.Tests/ESoft.P7.Tests.csproj
```

Expected: every command exits 0 with zero failures.

- [ ] **Step 7: Build the complete solution**

```powershell
dotnet build ESoft.Solution.sln --no-restore
```

Expected: build succeeds with zero errors.

- [ ] **Step 8: Review acceptance criteria and scope**

Confirm with evidence:

```text
authorized Product/Variant create and update: pass
global immutable SKU validation: pass
invalid Product cannot publish: pass
public API exposes Published active sellable data only: pass
base price comes from Products: pass
availability comes from Inventory projection: pass
versioned Product events update Search idempotently: pass
no unrelated service database access: pass
```

- [ ] **Step 9: Commit the completed Feature 1 verification slice**

```powershell
git add tests/ESoft.Feature1.Tests ESoft.Products ESoft.Inventory ESoft.Search ESoft.Contracts ESoft.AppHost README.md ESoft.Solution.sln
git commit -m "feat: complete product catalog management"
```
