# Product Catalog Management Design

## Purpose

Define the business domain and solution design for Feature 1, Product Catalog Management. The design evolves `ESoft.Products` from a read-only in-memory scaffold into the authoritative catalog and base-price service while preserving Inventory ownership of stock and Promotions ownership of discounts.

## Confirmed business decisions

The brainstorming questions and selected recommendations are:

1. **Who owns base price?** `ESoft.Products` owns effective-dated base prices for each Variant. `ESoft.Promotions` evaluates discounts without changing catalog base prices.
2. **How is availability exposed?** Products maintains an idempotent availability projection from versioned Inventory events. Inventory remains authoritative and Products never writes stock.
3. **What is the Product lifecycle?** `Draft -> Published -> Unpublished -> Archived`. Products that have been published are never hard-deleted.
4. **How are categories modeled?** A Product may belong to multiple categories in a hierarchy and must identify one primary category when published.
5. **How are attributes and options modeled?** Product attributes describe and filter the Product; Variant options define the concrete sellable combinations. Option combinations must be unique within a Product.
6. **Where do images live?** Product has a shared gallery. A Variant may override it with Variant-specific images and otherwise falls back to the Product gallery.
7. **What is the SKU uniqueness rule?** A normalized SKU is unique across the complete catalog, case-insensitively, and is never reused for another Variant, including after archival.
8. **How are published edits handled?** Valid changes to a Published Product take effect immediately with optimistic concurrency, audit records, and versioned events. A staged editorial approval workflow is deferred.
9. **How is unknown inventory treated?** Unknown or stale projected availability is not sellable. Checkout still revalidates against Inventory.
10. **How are contracts evolved?** Public V2 contracts expose Product and Variant explicitly. V1 remains temporarily as a compatibility view derived from the default Variant.

## Approaches considered

### Approach A: Aggregate-centered catalog service — selected

Use a behavior-rich Product aggregate with Variant entities, separate Category and Brand aggregates, EF Core persistence, public/admin APIs, effective-dated base prices, an Inventory availability projection, and transactional integration events.

Benefits:

- Enforces publishability, SKU, option-combination, price, and lifecycle invariants in one authoritative domain.
- Fits the existing Domain/Application/Infrastructure/API project boundaries.
- Supports durable data, event synchronization, audit, and concurrency without introducing a new service.

Trade-offs:

- More initial modeling and persistence work than simple CRUD.
- Product aggregate updates require careful optimistic-concurrency handling.

### Approach B: CRUD-centric normalized catalog

Expose database tables directly through application services and enforce most validation in API handlers.

Benefits:

- Faster initial endpoint delivery.
- Straightforward individual table updates.

Trade-offs:

- Business invariants become scattered across controllers and services.
- Concurrent updates can create invalid published Products or duplicate option combinations.
- Harder to publish consistent domain events.

### Approach C: Event-sourced catalog

Persist every catalog mutation as an event and rebuild Product state from its event stream.

Benefits:

- Complete historical reconstruction and strong audit semantics.
- Natural event integration.

Trade-offs:

- Introduces operational and modeling complexity not justified by current requirements.
- Increases migration, projection, testing, and support costs.

Approach A is selected because it provides explicit business boundaries and reliable events while remaining compatible with the existing architecture and YAGNI.

## Scope

Feature 1 includes:

- Administrative creation and maintenance of Products, Variants, Categories, Brands, attributes, option definitions, base prices, and image metadata.
- Product lifecycle transitions: draft, publish, unpublish, and archive.
- Public catalog list, detail, and authoritative base-price quote endpoints.
- Durable Products-owned persistence and schema migrations.
- Global SKU uniqueness and permanent SKU reservation through retained Variant records.
- Inventory availability projection consumed from versioned Inventory events.
- Versioned Product lifecycle and pricing events for Search and other consumers.
- Authorization, auditability, optimistic concurrency, validation, pagination, health checks, and automated tests.

Feature 1 does not include:

- Inventory quantity or reservation writes.
- Promotion, coupon, tax, shipping, or final checkout calculations.
- Ratings and reviews; rating is a later read projection owned by Feature 8.
- Full-text search, relevance, popularity, or advanced faceting owned by Feature 2.
- Media binary storage or image processing. Products stores ordered image metadata and references to externally managed assets.
- A staged editorial approval workflow.
- Multi-market price lists or currency conversion. Each Variant has one effective base-price timeline with explicit currency.
- Hard deletion of Products, Variants, Categories, Brands, prices, or SKU history that has been externally visible.

## Business glossary

### Product

The customer-facing concept that groups shared identity and merchandising information. It owns:

- `ProductId`
- name and description
- Brand reference
- category memberships and `PrimaryCategoryId`
- descriptive attributes
- option definitions
- Product image gallery
- ordered Variants and `DefaultVariantId`
- lifecycle state
- aggregate version and audit timestamps

Product does not own stock quantity, promotion result, rating, or review content.

### Variant

A concrete sellable configuration within one Product. It owns:

- immutable `VariantId`
- immutable normalized SKU after creation
- one value for every Product option definition
- active/inactive status
- optional Variant image gallery
- effective-dated base prices

A Product without customer-selectable options contains exactly one default Variant with an empty option-value set.

### SKU

The business identifier of a Variant. It is normalized by trimming and converting to uppercase. Allowed characters remain letters, digits, hyphen, underscore, and period, with a maximum length of 100 characters.

SKU uniqueness is global and case-insensitive. Once assigned, a SKU cannot be changed or assigned to another Variant. A correction requires a replacement Variant with a new SKU while the old Variant is retained inactive or archived.

### Attribute

A descriptive Product-level key/value used for display and filtering, such as material or gender. Attribute keys are unique within a Product. Attributes do not create Variants.

### Option definition and option value

An option definition describes a Variant dimension such as Color or Size. Each Variant supplies exactly one value for every option definition. The resulting set of option values must be unique among the Product's Variants.

### Base price

The trusted catalog price for one Variant before promotions, tax, and shipping. A price contains amount, ISO currency, a stable price-version identifier, effective-from UTC, and optional effective-to UTC.

Price periods for a Variant cannot overlap. A Published Product must have a current base price for every active Variant. Changing currency starts a new price period; automatic currency conversion is not provided.

### Availability projection

A Products-owned read projection of Inventory's authoritative Variant availability. It stores Variant ID, SKU, availability state, source event version, occurred-at UTC, and received-at UTC. It never stores or changes authoritative stock.

## Aggregate boundaries

### Product aggregate

Product is the consistency boundary for:

- lifecycle transitions
- Variant membership
- default Variant selection
- unique option definitions and combinations
- category membership and primary-category selection
- Product/Variant image ordering
- non-overlapping Variant base-price periods
- publishability validation

The aggregate uses optimistic concurrency through a persisted row version. Administrative update requests must provide the expected version. A stale request returns `409 Conflict` with the current version and does not partially apply.

### Category aggregate

Category is independently managed because hierarchy changes affect many Products. It contains Category ID, unique normalized name within its parent, display name, optional parent ID, active status, and sort order. Cycles are prohibited.

An inactive Category cannot be added to a Product or used as the primary category for publishing. Existing published Products referencing a Category cannot be silently hidden by deactivation; category deactivation must fail while it remains a required active reference.

### Brand aggregate

Brand contains Brand ID, unique normalized name, display name, and active status. An inactive Brand cannot be assigned to or used to publish a Product. Brand deletion is not supported.

### Availability projection

Availability is not part of the Product aggregate and is updated independently by idempotent Inventory event consumers. This prevents stock-event traffic from causing Product aggregate contention.

## Lifecycle and publishability

Allowed Product transitions are:

```text
Draft -> Published
Published -> Unpublished
Unpublished -> Published
Draft -> Archived
Unpublished -> Archived
```

`Archived` is terminal. A Published Product must be unpublished before archival.

A Product is publishable only when all of the following are true:

- Name and description are present.
- An active Brand is assigned.
- At least one active Category is assigned and `PrimaryCategoryId` belongs to that set.
- At least one Product image exists with alt text and deterministic ordering.
- At least one Variant exists and `DefaultVariantId` references an active Variant.
- Every active Variant has a globally unique SKU.
- Every Variant supplies exactly one value for every option definition.
- Variant option combinations are unique.
- A Product with no option definitions has exactly one Variant.
- Every active Variant has exactly one effective base price at the publish timestamp.
- No Variant price periods overlap.

Draft Products may be incomplete. Public endpoints never expose Draft, Unpublished, or Archived Products.

A public Variant is sellable only when:

- its Product is Published;
- the Variant is active;
- it has an effective base price at the calculation timestamp; and
- its availability projection is `InStock` and not stale.

Availability staleness is configuration-driven and reported with `availabilityAsOfUtc`. Unknown or stale availability returns `Unknown` and `isSellable: false`. Orders must still obtain an authoritative Inventory decision during checkout.

## Application commands and queries

Administrative commands:

- Create Product draft.
- Update Product details and attributes.
- Assign Brand and Category memberships.
- Define, rename, reorder, and remove option definitions while preserving valid Variant combinations.
- Add or deactivate Variant.
- Select default Variant.
- Add future base price and close the previous price period transactionally.
- Add, reorder, and remove Product/Variant image metadata.
- Publish, unpublish, and archive Product.
- Create/update/deactivate Category.
- Create/update/deactivate Brand.

Public queries:

- List Published Products using bounded cursor or page-based pagination and basic Category/Brand filters.
- Get one Published Product including Variants, options, image references, base price, availability status, and sellability.
- Quote one Variant's authoritative base price at a specified calculation time.

Administrative queries return all lifecycle states, validation failures, current aggregate version, and audit metadata.

## API design

### Public V2

- `GET /api/v2/products`
- `GET /api/v2/products/{productId}`
- `GET /api/v2/products/{productId}/variants/{variantId}/quote?atUtc=...`

Collection responses are bounded and paginated. Public responses expose Product ID, Product fields, categories, Brand, attributes, option definitions, default Variant ID, Variant IDs/SKUs/options, effective base prices, image references, availability state/as-of time, and computed sellability.

### V1 compatibility

Existing V1 list, detail, and quote routes remain temporarily available. V1 list/detail selects the explicit default Variant for legacy `sku`, `price`, and `currency` fields. V1 never selects the first collection element implicitly. Deprecation is documented and observable.

### Administrative V1

Administrative routes are under `/api/v1/admin/catalog`. They use explicit command endpoints rather than exposing persistence entities. Product mutations require an expected version using `If-Match` or an equivalent version field.

All administrative routes require `EsoftPolicies.CatalogManage`. Anonymous access is limited to public Published Product queries.

Validation failures use standardized Problem Details. Not found returns `404`; invalid lifecycle or publishability returns `422`; stale aggregate version or global uniqueness conflict returns `409`; unauthorized/forbidden requests return `401/403`.

## Persistence design

Create a service-owned `ProductsDbContext` and migrations. The relational model contains:

- Products
- Variants
- VariantOptionValues
- ProductOptionDefinitions
- ProductAttributes
- Brands
- Categories
- ProductCategories
- ProductImages
- VariantImages
- CatalogPrices
- VariantAvailabilityProjections
- CatalogAuditRecords
- MassTransit inbox/outbox tables

Required database constraints include:

- global unique normalized SKU;
- unique Product option-definition key;
- unique Variant option combination represented by a deterministic combination fingerprint;
- unique normalized Brand name;
- unique normalized Category name within parent;
- one primary Category per Product;
- one default Variant per Product;
- non-negative price amount;
- UTC timestamps;
- optimistic-concurrency token on Product, Brand, and Category.

Cross-row invariants such as non-overlapping price periods and Category cycle prevention are enforced in domain/application logic and covered by transactional tests. Database constraints provide the final protection for uniqueness and concurrency.

The in-memory repository is removed from runtime registration. Deterministic development seed data is implemented through an explicit idempotent seeder, not implicit startup migration.

## Events and integrations

Products publishes versioned integration events through the transactional outbox:

- `ProductPublished`
- `ProductChanged`
- `ProductUnpublished`
- `ProductArchived`
- `VariantChanged`
- `VariantBasePriceChanged`

Events carry message ID, aggregate ID, aggregate version, occurred-at UTC, correlation context, and the minimum consumer-facing snapshot required by Search or other read models. Consumers use aggregate version to ignore stale or duplicate updates.

Products consumes a new Inventory-owned versioned availability event keyed by Product ID, Variant ID, and SKU. The consumer uses inbox deduplication and applies only a higher source version. Out-of-order or duplicate events do not regress the projection.

Search consumes Product lifecycle and change events. It does not call the Products database and does not become the catalog source of truth.

## Images

Products stores image metadata only:

- immutable image ID
- asset URI or object key
- alt text
- display order
- optional content type, width, and height supplied by the media boundary

The Product gallery is the default. A non-empty Variant gallery overrides it for that Variant. Asset upload, malware scanning, resizing, and CDN delivery are external capabilities and are not implemented inside Feature 1.

## Auditing and observability

Administrative mutations record actor ID, action, entity ID, correlation ID, occurred-at UTC, old version, new version, and a non-sensitive change summary. Lifecycle, SKU, price, Brand, Category, and image changes are auditable.

Logs and traces include correlation ID, Product ID, Variant ID, and command name without logging descriptions, access tokens, or other unnecessary user content. Readiness includes the Products database and message broker required for writes/events.

## Error and concurrency behavior

- Commands are atomic: no partial Product/Variant/category/price update is persisted.
- Duplicate SKU or option combination produces a deterministic conflict response.
- Concurrent administrative updates are rejected with the current version.
- Publishing returns all current publishability violations in one response.
- Inventory projection failures are retried and dead-lettered according to P4; public reads fail closed to unknown availability.
- Outbox publication failure does not roll back committed data silently; the event remains recoverable.

## Testing strategy

### Domain tests

- Lifecycle transition matrix.
- Publishability rule set and aggregated violations.
- Product without options requires one default Variant.
- Variant option completeness and combination uniqueness.
- SKU normalization, global uniqueness behavior, immutability, and no reuse.
- Base-price period overlap and effective-price selection.
- Category hierarchy cycle prevention.
- Product/Variant image fallback and deterministic ordering.

### Application and persistence tests

- Product aggregate round-trip through a new DbContext.
- Optimistic concurrency rejection.
- Database uniqueness constraints for SKU, Brand, Category, and option fingerprint.
- Transactional price change and outbox creation.
- Idempotent, ordered availability projection updates.
- Audit records for privileged mutations.

### API and authorization tests

- Administrator can mutate catalog; customer/support/anonymous identities cannot.
- Public endpoints expose only Published Products and active Variants.
- V2 exposes Variant-level SKU/price/availability.
- V1 derives legacy fields from explicit default Variant.
- Pagination bounds, Problem Details, `404`, `409`, and `422` behavior.

### Contract and integration tests

- Versioned Product events contain stable identifiers and aggregate versions.
- Search projection applies publish/change/unpublish events idempotently.
- Inventory availability events cannot regress Products projection.
- Quote returns Product ID, Variant ID, SKU, price version, amount, currency, and calculation timestamp.

### End-to-end smoke test

Create draft -> add catalog data and Variant -> set price -> publish -> apply Inventory availability event -> read public Product -> update base price -> observe versioned event -> unpublish and verify public invisibility.

## Migration and compatibility

Existing seeded Products are migrated or reseeded as Draft/Published records with one explicit default Variant. Existing Variant IDs and SKUs remain stable. V1 routes remain operational through a compatibility mapper while V2 consumers migrate.

No consumer may read Products tables directly. Search rebuilds from versioned Product events or a documented Products export endpoint if a full rebuild capability is later required.

## Acceptance mapping

- **Create/update Products and Variants with unique SKU validation:** admin commands, Product aggregate, immutable globally unique SKU, database index, authorization tests.
- **Prevent invalid Products from becoming visible:** explicit lifecycle, publishability validator, public Published-only queries, `422` responses.
- **Expose active sellable Products with authoritative price and availability:** Products-owned effective base price, Inventory projection with as-of/staleness, computed sellability, V2 Variant contract.
- **Publish versioned idempotent events:** transactional outbox, aggregate versions, stable identifiers, Search contract tests.

## Delivery slices

1. Domain model and tests.
2. EF Core persistence, migrations, concurrency, and seed data.
3. Administrative application commands and authorization.
4. Public V2 plus V1 compatibility contracts.
5. Product integration events and transactional outbox.
6. Inventory availability projection consumer.
7. Search synchronization and full integration/e2e verification.
