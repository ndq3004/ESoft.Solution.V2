# Feature 7 — Customer wishlists and saved items: implementation plan

**Status:** Planned on `codex/feature7-wishlist-saved-items`.

## Scope and boundaries

`ESoft.CRM` owns customer wishlists, saved-item references and notification subscriptions. `ESoft.Products` remains authoritative for product/variant identity, current price and sellability; `ESoft.Inventory` remains authoritative for stock; `ESoft.Cart` owns cart mutations; `ESoft.Notifications` owns delivery attempts. No service reads another service's database.

Feature 7 covers authenticated customers only. It supports multiple durable wishlists, saved variant management, current catalog enrichment, moving a sellable item to the authenticated cart, and opt-in price-drop/back-in-stock alerts. Sharing, collaboration, guest wishlists and recommendation ranking are out of scope.

## Recommended decisions

- Save a concrete `ProductId` and `VariantId`. When the UI starts from a product, it must resolve the selected/default variant before saving.
- Use CRM-generated wishlist and item IDs. Enforce unique normalized wishlist names per customer and one `(WishlistId, VariantId)` item per list.
- Derive customer ownership only from `ICurrentPrincipal.CustomerId`; never accept a customer ID from browser requests.
- Store identifiers and notification baselines in CRM, not mutable catalog price, product text or stock as authoritative data.
- Enrich wishlist reads through versioned Products contracts, preferably a bounded batch endpoint, and return an explicit unavailable/archived state when enrichment fails for an item.
- Moving an item to Cart is a server-orchestrated command: re-quote the variant, verify current sellability, set the authenticated cart item, then remove the wishlist item only after Cart succeeds. Use an idempotency key so retries do not duplicate side effects.
- Model price-drop and back-in-stock consent independently from general marketing email consent. Require both an enabled item subscription and an allowed customer/channel preference at send time.
- Consume versioned catalog price and availability events through an inbox. Deduplicate by event/message ID and notification condition so retries cannot send the same alert twice.

## API and contract outline

- `GET /api/v1/customers/me/wishlists` — list the current customer's wishlists with item counts.
- `POST /api/v1/customers/me/wishlists` — create a named wishlist; support an idempotency key.
- `GET /api/v1/customers/me/wishlists/{wishlistId}` — return items enriched with current product name, variant, price, currency and availability.
- `PUT /api/v1/customers/me/wishlists/{wishlistId}` — rename with `If-Match`.
- `DELETE /api/v1/customers/me/wishlists/{wishlistId}` — delete with `If-Match`; define behavior for the default list explicitly.
- `PUT /api/v1/customers/me/wishlists/{wishlistId}/items/{variantId}` — idempotently add/update a saved item and its alert choices.
- `DELETE /api/v1/customers/me/wishlists/{wishlistId}/items/{itemId}` — remove an owned item.
- `POST /api/v1/customers/me/wishlists/{wishlistId}/items/{itemId}/move-to-cart` — revalidate and move one item using current quantity, quote and availability.

All endpoints use DTOs, Problem Details, authorization, validation limits and opaque ETags. Cross-customer IDs return `404` to avoid disclosing resource existence. The move endpoint distinguishes archived/unknown variant, unavailable stock, price change, Cart dependency failure and concurrency conflict.

## Delivery slices

### 7A — CRM domain model and durable persistence

- Add `Wishlist` and `WishlistItem` aggregates/entities under the CRM customer boundary.
- Store customer ownership, normalized name, optional default flag, product/variant IDs, saved timestamp, desired quantity, alert flags, last-observed price/availability, UTC audit fields and optimistic concurrency versions.
- Enforce database uniqueness for `(CustomerId, NormalizedName)` and `(WishlistId, VariantId)` and define a safe per-customer wishlist/item limit.
- Add an additive EF Core migration, repository/query abstractions and deterministic default-list creation.
- **Proof:** data survives restart; duplicate retries do not create duplicate lists/items; constraints hold under concurrent requests.

### 7B — Customer-owned wishlist APIs

- Implement list/create/read/rename/delete list operations and add/update/remove item operations in CRM application services.
- Resolve ownership from the authenticated principal for every query and mutation; keep admin/customer policies separate.
- Add validation, Problem Details, `ETag`/`If-Match`, idempotency receipts for retryable writes and audit records without customer PII.
- Add Gateway routes and AppHost CRM wiring where missing.
- **Proof:** API tests cover `401`, missing customer claim, cross-customer access, `404`, `409`, validation, idempotent retry and happy paths.

### 7C — Current product, price and availability enrichment

- Add or reuse a Products batch-read contract keyed by variant IDs that returns current catalog identity, quote version, money, availability timestamp and sellability.
- Add a resilient CRM Products client with bounded timeout; retry only safe reads and preserve input ordering/missing-item results.
- Return saved metadata plus an enrichment status. Never silently treat stale stored observations as current values.
- Update the stored observation baseline only through an explicit, concurrency-safe process so reads remain side-effect free.
- **Proof:** wishlist reads show current values, archived variants remain removable, partial catalog failures are explicit, and CRM never accesses Products/Inventory storage directly.

### 7D — Move saved items to Cart

- Add a CRM application port/client for the authenticated Cart `set item` operation and propagate customer/service authorization, correlation and idempotency headers.
- On move, load the owned item, obtain the current Products quote/sellability, call Cart with the requested quantity, and remove the saved item only after Cart confirms success.
- Let Cart perform its existing authoritative product quote validation. Treat a changed price as current-price confirmation, not as authority from the wishlist snapshot.
- Make retry and partial-failure behavior deterministic: an already-moved item returns the recorded outcome, while Cart failure leaves the wishlist item intact.
- **Proof:** integration tests cover available item, unavailable/archived variant, changed price, duplicate retry, Cart timeout and successful removal after Cart mutation.

### 7E — Price-drop and back-in-stock notifications

- Define versioned `VariantPriceChanged` and `VariantAvailabilityChanged` integration contracts at the authoritative publishers or their projections.
- Add a CRM consumer/inbox that finds matching subscribed saved items, compares versioned observations and creates idempotent notification requests/outbox records.
- Evaluate item-level alert flags and current CRM communication preferences immediately before enqueue/send. Revoking consent suppresses pending unsent alerts where policy permits.
- Send minimal notification commands to `ESoft.Notifications`; avoid putting full profile or catalog data in broker messages and logs.
- Record condition keys such as `(WishlistItemId, AlertType, SourceVersion)` to prevent duplicate sends; update the baseline after the outcome is durably recorded.
- **Proof:** opted-in customers receive one alert per qualifying transition; non-opted-in customers, repeated events and non-qualifying price/stock changes send none.

### 7F — Web customer experience

- Add authenticated wishlist list/detail routes and navigation from the account area.
- Add save/remove controls on product cards and product detail, requiring a concrete variant and allowing list selection.
- Display current price, availability, price-change indicator, explicit unavailable state, alert controls and accessible loading/empty/error/conflict states.
- Add move-to-cart with current-price feedback and keep the item visible when the operation fails.
- Meet keyboard, focus, accessible-label and responsive-layout requirements.
- **Proof:** browser flow covers create list → save variant → reopen after a new session → view current state → move to Cart/remove → configure alerts.

### 7G — Verification, observability and operations

- Create `ESoft.Feature7.Tests` for domain invariants, EF persistence, migration, API authorization/concurrency/idempotency, Products/Cart contracts and notification event deduplication.
- Add metrics and traces for wishlist mutations, enrichment failures, move-to-cart outcomes, matched subscriptions, consent suppression and notification delivery requests.
- Run clean and upgrade CRM migration tests against SQL Server; document rollback, retention and customer-data deletion behavior.
- Build affected services and Web, run contract/integration tests with CRM, Products, Cart and Notifications, and execute an AppHost browser smoke test.
- **Proof:** automated suites pass, migration paths are recorded, no PII appears in telemetry, and the end-to-end acceptance flow is documented.

## Suggested implementation order

1. **7A + 7B:** durable ownership-safe CRUD and migration.
2. **7C:** current catalog enrichment and missing-item behavior.
3. **7D:** reliable move-to-cart orchestration.
4. **7E:** event-driven alerts with explicit consent and deduplication.
5. **7F + 7G:** Web experience, end-to-end verification and operational hardening.

## Completion criteria

Feature 7 is complete when an authenticated customer can manage one or more durable wishlists across sessions/devices; save and remove only their own concrete variants; see explicit current price and availability; and move a currently sellable item to their authenticated Cart using the current quote without losing the saved item on failure. Price-drop and back-in-stock alerts are delivered at most once per qualifying versioned transition and only while the customer remains explicitly opted in. Authorization, persistence, concurrency, idempotency, migration and cross-service contract tests pass without direct cross-service database access.

## Dependencies, decisions and gates

- Confirm default-list deletion/replacement behavior, list/item limits, desired-quantity limits and whether the same variant may appear in multiple lists.
- Confirm alert channels and consent policy, including the relationship between transactional wishlist alerts and the existing `MarketingEmailsEnabled` preference.
- Products/Inventory must expose or publish authoritative versioned price and availability changes. If those events are not release-ready, ship CRUD/enrichment/move-to-cart first and keep alerts behind a disabled feature flag.
- Service-to-service authentication must allow CRM to call Products and Cart without forwarding browser authority as a customer-controlled identifier.
- Notification provider credentials and external delivery verification remain environment gates; offline tests use deterministic fakes.
