# Feature 6 — Promotions, coupons and pricing rules

**Status:** Implemented on `codex/feature6-promotions-pricing`; AppHost end-to-end execution remains environment-gated.

## Scope and boundaries

`ESoft.Promotions` owns promotion definitions, coupon codes, eligibility and usage accounting. Cart may show an estimate, but `ESoft.Orders` performs the authoritative calculation during checkout and stores an immutable applied-promotion snapshot. No service reads another service's database.

## Recommended decisions

- Add a monotonically increasing promotion version and evaluate against an explicit UTC `evaluatedAt`.
- Represent money with the shared immutable `Money` primitive and reject currency mismatches.
- Use an atomic redemption/usage reservation keyed by `(promotionId, customerId, orderId)`; retries are idempotent.
- Make combination policy explicit: stackable promotions have a priority and deterministic order; non-stackable promotions exclude lower-priority candidates.
- Keep coupon code separate from the promotion definition so one promotion can have controlled codes and limits.
- Orders stores code, promotion ID/version, eligibility inputs, discount amount/currency and calculation timestamp per applied promotion.

## Delivery slices

### 6A — Domain and durable persistence

- Replace the in-memory repository with service-owned EF persistence and migrations.
- Model active windows, status, discount type/value, currency, minimum spend, product/category scope, customer scope, usage limits, per-customer limits, priority and combination policy.
- Add unique normalized code constraints, version/concurrency token, UTC timestamps and audit fields.

### 6B — Deterministic evaluation engine

- Add a single evaluation input containing customer, cart lines, subtotal, currency and evaluation time.
- Implement percentage, fixed amount, free-shipping and scoped discounts with decimal precision/rounding rules.
- Return a versioned result containing candidates, rejected reasons, selected promotions, discount breakdown and final payable subtotal.
- Ensure Cart preview and Orders submit use the same application service/contract.

### 6C — Eligibility and atomic redemption

- Enforce not-started/expired/disabled, minimum spend, product/category, customer and usage eligibility.
- Add atomic usage reservation and release/consume commands with idempotency keys.
- Test concurrent redemptions at the usage limit and duplicate order retries.

### 6D — APIs and administration

- Add authorized admin create, update, activate, deactivate and audit endpoints with `If-Match`.
- Keep public evaluation endpoint limited to safe cart/customer inputs; never accept client discount or total.
- Add Problem Details responses for invalid code, ineligible promotion, conflict and exhausted usage.

### 6E — Checkout and order snapshot

- Pass promotion code/selection from Cart to Orders as a choice only.
- Re-evaluate at submit time, reserve usage transactionally with order acceptance, and publish the applied-promotion snapshot in the order/outbox record.
- Release usage on failed/cancelled workflow according to the documented compensation rule.

### 6F — Web, observability and verification

- Show eligible savings, rejected-code explanations and final server-calculated totals.
- Add audit events, metrics for evaluation/rejection/redemption and correlation IDs.
- Add unit happy cases, boundary/expiry tests, concurrency tests, contract tests and a checkout end-to-end test.

## Completion criteria

Authorized users can manage all supported promotion types; Cart and Orders produce identical results for the same versioned input/time; expiry, eligibility, limits and combination rules are atomic; retries cannot double-redeem; and every accepted order contains an immutable promotion snapshot.

## Dependencies and gates

- Requires shared money/pricing primitives (P5), persistent storage (P2), authorization/audit (P3/P6) and checkout snapshot support (Feature 4).
- Before implementation, decide supported product/category identifiers, free-shipping integration, promotion stacking semantics and usage behavior for cancelled/refunded orders.
