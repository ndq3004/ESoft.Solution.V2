# Feature 4 — Secure Multi-Step Checkout: implementation plan

**Status:** Implemented. The anonymous `demo-checkout` endpoint remains Development-only; the Web checkout uses the authenticated production flow.

## Scope and boundary

Feature 4 turns an authenticated customer's Cart into one server-accepted Order. It owns checkout data capture, trusted calculation, validation, idempotent acceptance, immutable order snapshot, and the transactional handoff that starts the existing Orders workflow.

Feature 4.1 remains responsible for proving the entire cross-service workflow. Its detailed follow-on checklist is in `docs/implementations/Feature4.1-plan.md`.

## Recommended decisions

- The browser submits choices and an `Idempotency-Key`, never authoritative price or totals.
- `ESoft.Orders` calls Cart/Products, Promotions, Inventory and Shipping/Pricing ports to calculate and validate the final checkout result. It does not read another service's database.
- A checkout belongs to the authenticated `ICurrentPrincipal.CustomerId`; guest-demo identity is not used outside Development.
- A request preview is transient; the accepted Order stores an immutable final snapshot. Currency is single-currency per checkout.
- Keep the existing OrderSubmitted event/outbox/Saga start transaction. Do not duplicate Feature 4.1 consumers or compensation logic in this feature.

## Task checklist

### 1. Define the checkout contract and state

- Add versioned request/response contracts for contact selection, shipping address, billing address, shipping method, payment method and checkout summary.
- Add an explicit `CheckoutPreview` application model containing line totals, discount, tax, shipping fee, final total, currency and validation timestamp.
- Remove client-supplied price fields from the production create-order contract; retain the Development-only demo contract separately until Feature 4 is accepted.
- **Happy-path proof:** a valid authenticated request produces a server-calculated preview with all required totals.

### 2. Add trusted service ports and deterministic local implementations

- Add Orders-owned ports for Cart snapshot, promotion calculation, inventory validation and shipping/tax calculation.
- Products/Cart supply product and quantity inputs only; Orders obtains a fresh Product quote itself.
- Use documented deterministic local adapters where a full service contract is not yet available; adapters must return versioned inputs and never accept a client monetary amount.
- **Happy-path proof:** one seeded Cart produces a consistent USD checkout summary.

### 3. Persist the immutable accepted checkout snapshot

- Extend the Orders domain/persistence model with contact/address snapshots, shipping method, payment-method reference, per-line price/promotion/tax snapshots, shipping/tax totals and calculation timestamp.
- Add an additive Orders EF migration and retain existing Orders/history data.
- **Happy-path proof:** reload an accepted Order from `ESoft_Orders` without querying the live catalog.

### 4. Implement preview and submit application workflows

- `PreviewCheckout` revalidates Cart, Products, Promotions, Inventory, address and selected methods, and returns no durable Order.
- `SubmitCheckout` repeats the critical revalidation, creates the immutable snapshot, submission receipt, audit record and `OrderSubmitted` outbox message in one Orders transaction.
- Preserve existing unique idempotency receipt behavior; a repeated key with identical input returns the original accepted Order.
- **Happy-path proof:** submit returns one Order ID and a second identical request returns that same ID.

### 5. Expose authenticated Orders endpoints

- Add authenticated endpoints for checkout preview and submit, taking ownership from the current principal rather than a customer ID in the URL/body.
- Enforce `OrdersCreate`/ownership policies and validate the idempotency header.
- Disable/remove the Development demo route from Web usage once the authenticated route is available; it may remain local-only until Feature 4.1 demo documentation is updated.
- **Happy-path proof:** an authenticated customer can preview and submit only their own checkout.

### 6. Complete the Web checkout experience

- Replace the current demo submission with the authenticated preview/submit API.
- Capture contact, shipping and billing address, shipping method and payment method; render the server-calculated summary.
- Generate and retain one idempotency key for the user’s pending submission; clear Cart only after `202 Accepted`.
- Render accepted Order ID and initial status, with a link to its order detail.
- **Happy-path proof:** UI Cart → preview → submit → accepted order, with Cart cleared after acceptance.

### 7. Verify and document handoff to Feature 4.1

- Add happy-path API/application tests for preview, submission, snapshot persistence and idempotent replay.
- Build Orders, Cart and Web; apply the additive Orders migration to a clean local database.
- Document the precise `OrderSubmitted` outbox/Saga handoff, correlation ID and Feature 4.1 responsibilities.
- **Happy-path proof:** a manual local run shows an accepted persisted Order and its outbox/Saga-start record.

## Handoff to Feature 4.1

Feature 4 hands off a durably accepted `OrderSubmitted` event, its Order ID, idempotency receipt, correlation context and immutable snapshot. Feature 4.1 must consume that handoff without altering the accepted Order record outside the Orders service.

`CheckoutController.Submit` repeats Cart retrieval, Product quoting, local Inventory validation and deterministic promotion/tax/shipping calculation. `CreateOrderHandler` then writes the Order aggregate, checkout snapshot and `(CustomerId, IdempotencyKey)` receipt and publishes the V1 `OrderSubmitted` contract through the MassTransit EF bus outbox before the single `OrdersDbContext.SaveChangesAsync`. The Order ID is the workflow correlation ID used by the existing Saga. Feature 4.1 begins at outbox delivery and owns downstream inbox processing, reservation, payment, shipment, timeout and compensation proofs.

## Verification

- `ESoft.Feature4.Tests`: happy cases cover Cart-backed preview totals plus accepted snapshot/idempotent replay.
- Orders API, Cart API and Web production builds are the completion build gate.
- `Feature4CheckoutSnapshot` is additive and retains existing Orders/history rows.

## Completion criteria for Feature 4

The production authenticated checkout can preview and accept a Cart using server-owned calculations, persists an immutable snapshot and idempotency receipt, publishes its workflow-start message transactionally, and is usable from the Web UI. A successful accepted order is demonstrated; end-to-end fulfillment and compensation are verified in Feature 4.1.
