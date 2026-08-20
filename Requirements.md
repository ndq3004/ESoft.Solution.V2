# E-Commerce Enhancement Requirements

## Purpose

This document defines the ten highest-priority features for evolving ESoft into a complete e-commerce platform. The requirements build on the existing customer, order, inventory, payment, shipping, notification, and saga-based services.

## Document status and terminology

This is the business and solution baseline for the e-commerce enhancement. A feature marked **Foundation scaffolded** has the required assembly boundaries and an executable API, but it is not production-ready. **Partially implemented** means an existing workflow covers part of the requirement. **Planned** means implementation has not started. Completion requires all acceptance criteria plus the applicable prerequisite and non-functional requirements in this document.

## Prerequisite features

The following foundation features shall be completed before, or as the first enabling work for, the numbered e-commerce features below. They are prerequisites rather than customer-facing epics: each one supplies shared capabilities on which several of the numbered features depend.

### P1. Service boundaries and versioned contracts

**Scope:** Define the authoritative service and data owner for customers, identity, catalog, inventory, carts, orders, pricing/promotions, payments, shipping, and notifications. Replace template and duplicate endpoints with a consistent API surface, versioned HTTP and message contracts, shared identifiers, standardized validation and error responses, and documented compatibility rules. Provide one configured entry point for the web application, including routing and CORS policy.

**Done when:** Every numbered feature has a named data owner; the web application can reach the required services through documented contracts; contract changes can be introduced without silently breaking existing consumers; and placeholder Weather Forecast/demo payment endpoints are not part of the production surface.

### P2. Durable persistence and data lifecycle

**Scope:** Replace in-memory repositories for orders, inventory reservations, payments, and shipments with durable, service-owned storage. Add schema migrations, uniqueness and concurrency constraints, transactional boundaries, UTC timestamps, status-history records, backup/restore guidance, retention rules, and repeatable local seed data. Persist order line snapshots, including product/variant identifiers, SKU, display name, quantity, unit price, currency, discounts, tax, and totals, so historical orders do not change when catalog data changes.

**Done when:** Restarting any service does not lose business data; migrations can create or upgrade a clean environment; concurrent inventory and order updates cannot oversell or corrupt state; and an order can be reconstructed from its stored snapshot without calling the current catalog.

### P3. Identity, authentication, and authorization foundation

**Scope:** Select and integrate an identity provider using standards-based authentication. Establish customer, administrator, support, fulfillment, and reporting roles or policies; protect APIs and message-triggered administrative actions; propagate a stable customer identity and correlation context; and define secure secret, token, password-recovery, and personally identifiable information handling. Anonymous access shall be limited explicitly to public catalog and guest-session operations.

**Done when:** APIs reject unauthenticated or unauthorized operations by default; customer data is scoped to the signed-in customer; administrative operations require an appropriate policy; secrets are supplied outside source-controlled settings; and automated authorization tests cover the principal roles.

### P4. Reliable messaging and idempotent commerce workflows

**Scope:** Make the RabbitMQ/Redis saga flow production-safe with transactional outbox/inbox processing, idempotent consumers, stable message identifiers, retries with backoff, timeouts, dead-letter handling, poison-message inspection and replay, and explicit compensation rules. Add idempotency keys to order submission, payment charge/refund, inventory reserve/release, and other externally retried commands. Define reconciliation for workflows left in an unknown or partially completed state.

**Done when:** Redelivering any command or event does not create a duplicate order, charge, refund, reservation, or shipment; database commits cannot silently lose their related events; failed messages are observable and recoverable; and automated tests cover success, retry, timeout, duplicate delivery, and compensation paths.

### P5. Authoritative product, inventory, money, and pricing primitives

**Scope:** Establish canonical product and variant identifiers and SKU rules, inventory units and reservation states, and immutable money values containing amount and ISO currency. Define decimal precision and rounding, tax and shipping inputs, price effective dates, and the source of truth for sellability and price. Clients may display estimates but shall never supply an authoritative price or payable total; the server shall calculate and snapshot all totals from trusted catalog, inventory, pricing, promotion, tax, and shipping data.

**Done when:** The Orders API does not trust client-supplied unit prices or totals; inventory is reserved against a specific variant/SKU with concurrency protection; all monetary calculations use an explicit currency and documented rounding rule; and the same calculation inputs produce the same cart, checkout, order, payment, and refund totals.

### P6. Operational, security, and delivery baseline

**Scope:** Standardize supported .NET and package versions and resolve known high-severity dependency vulnerabilities. Add centralized exception handling, structured logs with correlation/order/customer identifiers, health/readiness checks for databases and brokers, distributed traces and metrics, audit events for privileged and financial changes, rate limiting, input limits, secure headers, and environment-specific configuration. Provide automated build, unit, integration, contract, and end-to-end smoke-test pipelines, plus a repeatable local environment for all required dependencies.

**Done when:** A clean checkout builds and tests in automation; deployed services expose meaningful readiness and diagnostics without leaking sensitive data; operators can trace an order across services and identify/replay a failed workflow; privileged and financial changes are auditable; and dependency/security checks have no unresolved high-severity findings.

### P7. Aspire-compatible service defaults with optional developer AppHost

**Scope:** Establish a shared `ESoft.ServiceDefaults` library that adopts the applicable .NET Aspire conventions for OpenTelemetry, health endpoints, service discovery, and resilient service-to-service HTTP communication without requiring an Aspire AppHost. Provide `ESoft.AppHost` only as optional local developer tooling, with a lightweight Core profile and an opt-in Full profile that orchestrates services and local infrastructure. Services shall remain independently runnable from the CLI, IDE, tests, Docker Compose, CI, and the selected production orchestrator. Keep API-specific behavior such as Problem Details, security headers, audit abstractions, and authorization helpers in `Esoft.Core`; move host-level observability, health, discovery, and HTTP resilience into Service Defaults. Apply standard timeout, bounded retry with backoff, circuit-breaker, connection lifetime, and telemetry policies through `Microsoft.Extensions.Http.Resilience`/Polly, with stricter idempotency-aware rules for financial and state-changing operations. Correct the HTTP pipeline so authenticated requests are rate-limited by stable customer identity and anonymous requests by client IP.

**Done when:** Only the developer-only AppHost project references Aspire hosting packages; no production project requires AppHost to start; every executable service applies the shared defaults and can still start independently; AppHost can start its Core profile and wire dynamic endpoints, while Full can model all services and local dependencies without silently applying EF migrations; service endpoints can be supplied by normal configuration or a discovery provider; outgoing HTTP calls have observable timeout/retry/circuit-breaker behavior without retrying unsafe operations blindly; rate limiting executes after authentication and before authorization so customer quotas are isolated while anonymous quotas remain IP-based; health and telemetry behavior remains compatible with P6; and automated tests cover independent startup, service resolution, trace propagation, retry/timeout/circuit-breaker behavior, customer/IP quota isolation, and `429 Too Many Requests`.

### P8. Conditional distributed-database sharding pilot

**Status:** Planned for a later stage after several customer-facing features are operating with representative data and traffic. P8 is not a prerequisite for the initial feature releases and shall not be started solely to anticipate hypothetical scale.

**Scope:** Select exactly one service-owned database as the first distributed-database/sharding candidate, based on measured storage growth, write/read throughput, latency, hotspot, availability, tenancy, and data-locality evidence. Document why vertical scaling, indexing, caching, read replicas, archival, and table partitioning are insufficient before introducing application-level sharding. Define a stable shard key and global identifier strategy; shard routing and discovery; ownership of cross-shard queries; transaction, uniqueness, referential-integrity, outbox/inbox, reporting, and reconciliation boundaries; schema migration and backward-compatibility rules across mixed shard versions; shard provisioning, rebalancing, split/merge, backup/restore, disaster recovery, observability, and capacity thresholds. Build the routing and persistence abstractions inside the selected service only, without exposing physical shard locations through domain or public contracts. Provide an online migration plan from the existing single database using validated backfill and change capture or another explicitly controlled cutover strategy, with rollback and data-integrity verification. Other services shall continue to access the selected service through its versioned API/events and shall never query its shards directly.

**Done when:** The selected service and shard key are justified by production-like evidence; automated tests prove deterministic routing, global ID uniqueness, shard isolation, idempotency, transaction-boundary behavior, mixed-version schema compatibility, cross-shard query limits, rebalance/cutover, failure recovery, and rollback; load and failure tests demonstrate that sharding meets documented capacity and availability targets without creating unacceptable hotspots or fan-out; operators can identify shard ownership, health, lag, capacity, and failed migrations; backup/restore and disaster-recovery drills cover individual shards and the routing metadata; and the pilot can be disabled or rolled back without breaking external contracts or corrupting data.

### Recommended prerequisite sequence

1. Complete P1 and the shared portions of P5 to settle ownership, identifiers, contracts, and calculation rules.
2. Implement P2 and P3 so subsequent features are durable and access-controlled from their first release.
3. Implement P4 before connecting checkout to live inventory, payment, and shipping workflows.
4. Establish P6 alongside P1-P4 and require its completion before a production release.
5. Establish P7 after P6 to consolidate host-level defaults and resilient service communication; P7 is required before a production release, while its AppHost remains optional local developer tooling.
6. Reassess P8 only after representative features, data volumes, and production-like load measurements exist. Implement it for one selected service only when documented capacity or availability thresholds justify sharding.

Feature 1 may begin after P1 and the product/variant portions of P5 are agreed. Features 2, 3, and 5 may then proceed against stable catalog and identity contracts. Features 4, 6, and 9 require P2-P5 to be complete because they move inventory and money. Features 7, 8, and 10 require P2, P3, and the relevant audit/observability portions of P6. P7 standardizes runtime integration and resilience for all features and must be complete before production release. P8 is a conditional later-stage scaling initiative and must be triggered by evidence rather than treated as an automatic prerequisite.

## Service ownership and current implementation

| Capability | Authoritative owner | Supporting services | Current status |
| --- | --- | --- | --- |
| Product catalog | `ESoft.Products` | Inventory, Search | Planned; the existing Products API is a template |
| Product discovery | `ESoft.Search` read model | Products, Inventory | Foundation scaffolded with an in-memory index |
| Shopping cart | `ESoft.Cart` | Products, Inventory, Promotions, Identity | Foundation scaffolded with an in-memory repository |
| Authentication and credentials | `ESoft.Identity` | CRM | Foundation scaffolded; token issuance and policy enforcement are not implemented |
| Customer profile and addresses | `ESoft.CRM` | Identity | Partially implemented; profile expansion is required |
| Promotions and coupons | `ESoft.Promotions` | Cart, Orders | Foundation scaffolded with basic percentage and fixed discounts |
| Checkout and order orchestration | `ESoft.Orders` | Cart, Promotions, Inventory, Payments, Shipping | Partially implemented through the Order Saga |
| Notifications | `ESoft.Notifications` | All event-producing services | Foundation scaffolded with a development sender |
| Reviews and wishlists | Products and CRM respectively | Orders, Notifications | Planned |
| Reporting and administration | Reporting read model, to be defined | All commerce services | Planned |

The service named as authoritative owner controls writes and the canonical record for its capability. Supporting services shall consume versioned APIs or events and shall not write directly to another service's data store.

## 1. Product Catalog Management

**Title:** Product Catalog Management

**Description:** The platform shall provide a centralized catalog where authorized administrators can create, update, publish, unpublish, and categorize products. A product shall contain one or more variants. Each sellable variant shall have a unique SKU and may define variant-specific attributes, price, images, inventory status, and active status. A product without customer-selectable options shall use a single default variant. Customers shall only see products and variants that are active and available for sale.

**Owner:** `ESoft.Products`  
**Priority:** P0 - Must have  
**Current status:** Planned

**Acceptance criteria:**

- An authorized catalog administrator can create and update products and variants, and the system enforces a unique SKU for every sellable variant.
- Publishing rules prevent incomplete or invalid products from becoming customer-visible.
- Public catalog responses contain only active, sellable products and expose price and availability from their authoritative sources.
- Catalog changes publish versioned events that allow Search and other read models to update idempotently.

## 2. Product Search, Filtering, and Sorting

**Title:** Product Search, Filtering, and Sorting

**Description:** Customers shall be able to search for products by keyword and browse products by category. Search results shall support filtering by relevant properties such as category, brand, price range, rating, attributes, and stock availability. Customers shall also be able to sort results by relevance, price, popularity, rating, and newest arrival. The system shall return clear feedback when no products match the selected criteria.

**Owner:** `ESoft.Search`  
**Priority:** P1 - High  
**Current status:** Implemented: durable Cart storage, trusted Product quotes, guest-session Cart, authenticated ownership routes, merge, revalidation snapshot and Web storefront integration.

**Acceptance criteria:**

- Search consumes product changes without becoming an independent source of catalog truth.
- Keyword, category, brand, price, rating, attribute, and availability filters can be combined and paginated.
- Sorting supports relevance, price, popularity, rating, and newest arrival with deterministic results.
- Search meets the documented performance target and recovers its index from authoritative product events or a full rebuild.

## 3. Shopping Cart

**Title:** Persistent Shopping Cart

**Description:** Customers shall be able to add products and variants to a cart, change quantities, remove items, and view a calculated subtotal before checkout. The system shall validate current price, product status, and available inventory whenever the cart is updated or retrieved. A signed-in customer's cart shall persist across sessions and devices, while a guest cart shall be maintained for the current shopping session and merged with the customer's saved cart after sign-in.

**Owner:** `ESoft.Cart`  
**Priority:** P0 - Must have  
**Current status:** Demo-ready (guest happy path): durable Cart storage, server-owned Product quote, guest Cart operations, checkout snapshot and Web-to-Orders demo handoff are implemented. The deferred production items are listed below.

**Acceptance criteria:**

- Guest and signed-in customers can add, update, and remove variant-specific cart lines.
- The server obtains current price and sellability from trusted services and does not trust client-supplied unit prices.
- Signed-in carts survive service restarts and are available across devices; guest carts merge deterministically after sign-in.
- Cart responses identify price, stock, or product-status changes and calculate totals using the shared money rules.

**Deferred TODO after the order demo:**

- Complete the signed-in Web Cart flow, including loading `/api/v1/carts/me` and merging the guest Cart immediately after sign-in.
- Add a Cart-to-Inventory availability contract and report actual stock changes; Order acceptance remains the authoritative final inventory-reservation decision.
- Replace the process-memory guest store with an expiring distributed/session-backed store for multi-instance deployment.
- Add API happy cases for signed-in Cart and guest merge, then production-grade concurrency and failure coverage.

## 4. Secure Checkout

**Title:** Secure Multi-Step Checkout

**Description:** The platform shall provide a checkout process that captures or selects customer contact details, shipping address, billing address, shipping method, and payment method before final order confirmation. The system shall present an order summary containing item prices, discounts, shipping fees, taxes, and the final payable amount. Before submitting an order, the system shall revalidate inventory and pricing and prevent duplicate orders caused by repeated submissions.

**Owner:** `ESoft.Orders`  
**Priority:** P0 - Must have  
**Current status:** Implemented. Authenticated Cart-backed preview/submit, server-owned revalidation and totals, immutable checkout snapshot, stable idempotent acceptance, transactional workflow handoff, Web review/confirm flow and happy-case tests are complete. See `docs/implementations/Feature4-plan.md`.

**Acceptance criteria:**

- Checkout returns a server-calculated summary containing currency, line totals, discounts, tax, shipping, and final total.
- Order submission revalidates cart, price, promotion, inventory, addresses, shipping option, and payment method.
- Reusing an idempotency key cannot create a duplicate order, charge, reservation, or shipment.
- A successful submission creates an immutable order snapshot and starts the reliable Saga workflow; a failed workflow follows documented compensation rules.

## 4.1. Reliable Order Workflow Demonstration

**Title:** Reliable Order Submission and Fulfillment Workflow

**Description:** The platform shall provide a demonstrable end-to-end order workflow that begins with a persisted cart checkout and finishes in either a completed order or a compensated failure. The workflow shall make its reliability mechanisms observable: order acceptance persists the immutable order snapshot, idempotency receipt, audit data, and an integration event through a transactional outbox; Inventory, Payment, and Shipping consume commands idempotently through inbox/outbox processing; and the Orders Saga coordinates success, retry, timeout, and compensation. The initial demonstrator may use deterministic local payment and shipping adapters, but it shall use the same versioned contracts, durable stores, correlation identifiers, and recovery behavior as the production workflow.

**Owner:** `ESoft.Orders` orchestration; `ESoft.Cart`, `ESoft.Inventory`, `ESoft.Payments`, and `ESoft.Shippings` own their respective commands and durable records

**Priority:** P0 - Must have

**Current status:** Planned reliable workflow slice; Orders persistence and Saga foundation are partially implemented. See `docs/implementations/Feature4.1-plan.md`.

**Acceptance criteria:**

- A customer can submit a persisted cart from the Web UI with a stable idempotency key; the server obtains trusted product quotes, writes one immutable order snapshot, and returns the accepted order identity and initial status.
- Order acceptance writes the Order, submission/idempotency receipt, audit record, and `OrderSubmitted` integration message in one local database transaction; retrying the same command cannot create a duplicate order or outbox message.
- Inventory reservation, deterministic payment authorization, and shipment creation consume versioned messages idempotently, persist their own outcomes, and publish their next event through their own transactional outbox without writing another service's database.
- The Orders Saga advances a successful order through reservation, payment, and shipment; a simulated payment, shipping, timeout, or duplicate-delivery failure is correlated, retried only when transient, and triggers the documented compensating action such as releasing inventory.
- The Web UI shows the accepted order and a status timeline; operators can correlate the order, Saga state, inbox/outbox records, retry/dead-letter outcome, and audit events using the same correlation identifier.
- A local end-to-end test and a repeatable manual demo prove both the success path and one compensation path against provisioned service databases and RabbitMQ.

## 5. Customer Accounts and Address Book

**Title:** Customer Account and Profile Management

**Description:** Customers shall be able to register, sign in, sign out, recover access, and manage their profile securely. A customer account shall support multiple saved shipping and billing addresses, with one default address of each type. Customers shall be able to view their order history and saved preferences. Personally identifiable information and credentials shall be protected through appropriate authentication, authorization, validation, and encryption controls.

**Owner:** `ESoft.Identity` for credentials and access; `ESoft.CRM` for profiles and addresses  
**Priority:** P0 - Must have  
**Current status:** Foundation scaffolded for registration and credential verification; profile work is partial

**Acceptance criteria:**

- Customers can register, authenticate, sign out, and complete secure account recovery through the selected identity provider.
- APIs validate standards-based access tokens and enforce customer and administrative authorization policies.
- Customers can manage multiple validated addresses and select one default shipping and billing address.
- Password hashes, tokens, secrets, and personal data are never exposed through API responses or logs.

## 6. Promotions, Coupons, and Pricing Rules

**Title:** Promotions and Discount Management

**Description:** Authorized administrators shall be able to configure percentage discounts, fixed-amount discounts, product or category promotions, minimum-spend rules, free-shipping offers, and coupon codes. Each promotion shall support an active period, eligibility conditions, usage limits, and combination rules. The platform shall validate discounts during cart and checkout calculations, display the savings to the customer, and prevent expired, ineligible, or overused promotions from being applied.

**Owner:** `ESoft.Promotions`  
**Priority:** P1 - High  
**Current status:** Foundation scaffolded for basic percentage and fixed discounts

**Acceptance criteria:**

- Authorized users can create, activate, deactivate, and audit all supported promotion types and eligibility rules.
- Cart and Orders receive the same result for the same versioned promotion inputs and calculation time.
- Expiration, usage limits, customer eligibility, product eligibility, and combination rules are enforced atomically.
- Orders store an immutable snapshot of each applied promotion and its monetary effect.

## 7. Wishlist and Saved Items

**Title:** Customer Wishlist

**Description:** Signed-in customers shall be able to save products to one or more wishlists, remove saved products, and move available products from a wishlist to the cart. Wishlist entries shall persist across sessions and devices. The platform shall show the current price and availability of saved products and may notify customers when a saved item is back in stock or reduced in price, subject to customer communication preferences.

**Owner:** `ESoft.CRM`  
**Priority:** P2 - Medium  
**Current status:** Planned

**Acceptance criteria:**

- A signed-in customer can create wishlists and add or remove products without accessing another customer's data.
- Moving an item to Cart uses the current variant, price, and availability and clearly reports unavailable items.
- Wishlist data is durable across sessions and devices.
- Price-drop and back-in-stock notifications are sent only when the customer has opted in.

## 8. Ratings and Reviews

**Title:** Verified Product Ratings and Reviews

**Description:** Customers shall be able to submit a rating and written review for products they have purchased after the order reaches an eligible status. Product pages shall display the average rating, rating distribution, and approved reviews. Authorized administrators shall be able to moderate reviews, and customers shall be able to report inappropriate content. The system shall prevent duplicate reviews for the same purchased product unless review editing is allowed.

**Owner:** `ESoft.Products` review module  
**Priority:** P2 - Medium  
**Current status:** Planned

**Acceptance criteria:**

- Only an authenticated customer with an eligible completed purchase can review that purchased product.
- The configured uniqueness rule prevents duplicate reviews while allowing controlled edits where permitted.
- Moderation and reporting actions are authorized, timestamped, and auditable.
- Product rating summaries are recalculated consistently from approved reviews.

## 9. Order Tracking, Cancellation, and Returns

**Title:** Post-Purchase Order Management

**Description:** Customers shall be able to view order details and a clear status timeline from order placement through payment, fulfillment, shipment, delivery, cancellation, return, and refund. Eligible orders or order items shall support cancellation before fulfillment and return requests within a configurable return window. The system shall coordinate inventory release, payment refund, shipment updates, and customer notifications while preserving a complete audit history of every status change.

**Owner:** `ESoft.Orders`  
**Priority:** P1 - High  
**Current status:** Partially implemented for Saga processing and shipping-failure compensation

**Acceptance criteria:**

- Customers can retrieve only their own orders and see an ordered, timestamped status history.
- Cancellation and return eligibility is calculated from configurable rules and current fulfillment state.
- Accepted cancellations and returns trigger idempotent inventory, payment, shipping, and notification workflows.
- Every state transition, decision, failure, retry, compensation, and administrator override is auditable.

## 10. Administration, Reporting, and Alerts

**Title:** E-Commerce Administration Dashboard

**Description:** Authorized business users shall have a dashboard for monitoring sales, orders, revenue, refunds, payment failures, fulfillment performance, top-selling products, low-stock products, and customer activity. Reports shall support date and status filters and export to a common format such as CSV. The system shall generate actionable alerts for low inventory, failed payments, failed saga steps, delayed shipments, and unusual order activity, with access controlled by administrative roles.

**Owner:** Reporting read model and administration API, to be defined during P1  
**Priority:** P2 - Medium  
**Current status:** Planned

**Acceptance criteria:**

- Authorized roles see only the dashboards, reports, and operations allowed by policy.
- Metrics are derived from documented event sources and show their data freshness and reporting timezone.
- Filters and CSV exports produce consistent totals for the same inputs and protect against spreadsheet formula injection.
- Operational alerts contain enough correlation context to investigate failed payments, Sagas, inventory, and shipments without exposing sensitive data.

## Integration requirements

### INT-1. API and event contracts

All synchronous APIs and asynchronous messages shall be versioned and documented. Breaking changes require a supported migration period. Requests shall carry correlation identifiers, and commands that can be retried shall carry idempotency identifiers. Shared contracts may define transport shapes, but service-owned domain models shall not be shared across service boundaries.

### INT-2. Cart and checkout flow

Cart shall obtain authoritative catalog and pricing data from Products and promotion results from Promotions. At checkout, Orders shall request or receive a validated cart snapshot, revalidate product sellability and inventory, calculate final totals, and persist an immutable order snapshot before starting the Order Saga. A cart shall be cleared only after order submission is durably accepted.

### INT-3. Search synchronization

Products shall publish product and variant lifecycle events. Search shall consume these events idempotently and update its read model. Inventory availability updates may be projected into Search, but Inventory remains authoritative. The index shall support a full rebuild without interrupting authoritative catalog writes.

### INT-4. Identity and customer ownership

Identity shall own credentials, authentication, token issuance, and account security state. CRM shall own customer profile, addresses, communication preferences, and wishlist data. The two services shall share a stable, non-secret customer identifier through versioned contracts rather than direct database access.

### INT-5. Promotion consistency

Cart may display an estimated discount, but Orders shall obtain the authoritative promotion decision during checkout. Promotion evaluation shall accept a defined calculation timestamp and relevant customer, product, quantity, currency, and subtotal inputs. The applied decision shall be stored with the order.

### INT-6. Notification delivery

Notifications shall consume versioned business events rather than being called from domain entities. Producers include Orders, Payments, Shipping, Inventory, Promotions, Identity, and CRM. Notification processing shall respect customer preferences, use idempotency to prevent duplicate delivery, retry transient provider failures, and record delivery outcomes without storing sensitive message content longer than required.

## Non-functional requirements

### NFR-1. Security and privacy

- All non-public endpoints shall require authenticated identities and explicit authorization policies.
- Services shall use encrypted transport, externally managed secrets, least-privilege credentials, input validation, rate limiting, and secure audit logging.
- Sensitive credentials, tokens, payment data, and personal data shall not appear in logs, error responses, events, or analytics exports.
- Identity shall use a standards-based provider and supported password hashing; the scaffolded credential-verification endpoint is not the production authentication design.

### NFR-2. Data durability and consistency

- Business data shall use durable service-owned storage with migrations, backups, restore procedures, and retention policies.
- Optimistic concurrency or equivalent controls shall protect carts, inventory, promotions, and workflow state from lost updates.
- Cross-service consistency shall use reliable events, idempotency, reconciliation, and explicit Saga compensation rather than distributed database transactions.

### NFR-3. Availability and resilience

- Each deployable API shall expose liveness and readiness checks for its own process and required dependencies.
- External calls shall use documented timeouts, bounded retries with backoff, and circuit-breaking where appropriate.
- Message failures shall move to an observable dead-letter path and support controlled replay.
- Service-level objectives and recovery targets shall be agreed before production deployment.

### NFR-4. Performance and scalability

- Performance targets shall be defined and load-tested for catalog browsing, search, cart updates, checkout acceptance, and administrative reports.
- APIs returning collections shall use bounded pagination and enforce request-size limits.
- Search, reporting, and other read-heavy capabilities shall scale independently through read models without taking ownership away from transactional services.

### NFR-5. Observability and auditability

- Logs, metrics, and distributed traces shall carry correlation identifiers across HTTP, messages, and Saga steps.
- Operators shall be able to trace an order from checkout through inventory, payment, shipping, compensation, and notification delivery.
- Authentication changes, promotion changes, refunds, cancellations, returns, and administrative actions shall produce immutable audit records.

### NFR-6. Quality and delivery

- Every service shall have unit tests for domain rules, integration tests for infrastructure adapters, and contract tests for published APIs and events.
- Checkout and post-purchase workflows shall have end-to-end tests for success, rejection, timeout, duplicate delivery, retry, and compensation scenarios.
- A clean checkout shall restore, build, test, and pass dependency/security scanning in automated delivery pipelines.

## Production-readiness gaps as of this revision

| Service or area | Current foundation | Required before production |
| --- | --- | --- |
| Cart | Cart aggregate, API operations, repository abstraction | Durable distributed storage, guest sessions, cart merge, concurrency, authoritative price and inventory validation |
| Identity | Registration, PBKDF2 hashing, credential verification | Selected identity provider, token issuance and validation, recovery, lockout/MFA policy, role/policy enforcement, durable storage |
| Promotions | Basic percentage and fixed discounts | Eligibility, scope, usage limits, stacking, free shipping, atomic redemption, audit history, durable storage |
| Notifications | Channel model, status tracking, sender abstraction | Real email/SMS/push providers, preferences, templates, event consumers, retries, deduplication, dead-letter handling, durable storage |
| Search | Product document, filters, sorting, index abstraction | Production search engine, pagination, relevance/popularity/newest behavior, event consumers, index rebuild and monitoring |
| Products | Template API | Full catalog domain, persistence, administration, variants, images, price ownership, product lifecycle events |
| CRM | Existing customer foundation | Authenticated profile and address management, communication preferences, wishlist ownership, privacy lifecycle |
| Orders and Saga | Order submission and demo Saga with compensation | Secure checkout, trusted calculation, durable repositories, outbox/inbox, idempotency, history, cancellation, returns, reconciliation |
| Platform | Separate services and buildable solution | Gateway/routing decision, CORS, centralized errors, health checks, telemetry, tests, deployment configuration, dependency remediation |

## Delivery priority

1. Complete prerequisites P1-P6 and productionize Identity, Products, Cart, and the shared money/pricing rules.
2. Implement secure checkout by integrating Cart, Promotions, Inventory, Payments, Shipping, and the durable Order Saga.
3. Productionize Search and Notifications through reliable product and commerce events.
4. Deliver post-purchase order management, then wishlist and verified reviews.
5. Build reporting and administration from audited event-driven read models.

Moving to a later stage does not waive incomplete prerequisites or acceptance criteria from an earlier stage.
