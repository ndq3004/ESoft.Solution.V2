# Feature 3 — Persistent Shopping Cart

`ESoft.Cart` owns cart state. Product name, SKU, price, currency and price-version are always obtained from `ESoft.Products`; the Web client submits only a product, optional variant and quantity.

## Local development

Apply the Cart migration after setting a local `ConnectionStrings__Cart` value:

```powershell
dotnet ef database update --project ESoft.Cart\ESoft.Cart.Infrastructure\ESoft.Cart.Infrastructure.csproj --startup-project ESoft.Cart\ESoft.Cart.API\ESoft.Cart.API.csproj --context CartDbContext
```

Start Products on `http://localhost:5101` and Cart on `http://localhost:5102`. In Development, Cart permits the local Web origins on port `5173`.

## Ownership and lifecycle

- Authenticated carts are persisted in `ESoft_Cart` through `Carts` and `CartLines`.
- A guest supplies an `X-Cart-Session` key and receives a session-scoped Cart; it is merged into the authenticated Cart through `POST /api/v1/carts/me/merge-guest` after each line is quoted again.
- Guest routes are under `/api/v1/guest-carts`. The React storefront creates and retains the opaque session key locally, but product pricing remains server-owned.
- Removing a line uses its Variant ID, so a Product with multiple variants cannot remove the wrong cart line.
- The signed-in API has `/api/v1/carts/me` endpoints. The customer identity comes from the authenticated principal, while the legacy customer-ID routes retain the same ownership policy for compatibility.

## Checkout handoff

Feature 3 owns the current quoted cart state. Every Cart read obtains fresh product quotes; it exposes `POST /api/v1/carts/me/checkout-snapshot` and `POST /api/v1/guest-carts/checkout-snapshot` for a revalidated, server-owned snapshot. Responses mark price or product-display changes detected during revalidation. A non-sellable or missing Product quote fails the revalidation instead of allowing an untrusted checkout.

Feature 4.1 consumes this fresh snapshot and remains responsible for Order submission, transactional outbox, Saga orchestration and compensation. Inventory makes the final reservation decision during order acceptance.

## Guest order demonstrator

For the local happy-path demonstrator, the Web checkout page first requests the guest Cart snapshot and submits only its product IDs, variant IDs and quantities to `POST /api/v1/demo-checkout` in Orders. Orders re-quotes Products itself and accepts a stable Cart-session header plus an idempotency key. The demo endpoint derives an isolated demo customer identity from the guest session; it is not the production authenticated checkout endpoint. After `202 Accepted`, the Web client clears the guest Cart.

Deferred after the demonstrator: signed-in Web Cart and merge UX, Cart availability/stock-change projection, distributed guest-session storage, and broader API/concurrency coverage. Orders remains the authority for final inventory reservation.

## Happy-path verification

1. Add a published seeded Product from `/products`.
2. Open `/cart`; refresh the page and confirm the API-backed cart is restored.
3. Change quantity and remove the line; confirm server-calculated subtotal updates.
4. Call the guest `checkout-snapshot` endpoint and confirm its totals are generated from the revalidated Product quote.
5. Build Cart API and Web, then run `dotnet test tests\ESoft.Feature3.Tests\ESoft.Feature3.Tests.csproj` for the durable Cart happy path.
6. Start Orders locally, submit the Checkout form, and confirm an accepted order ID is shown before the Cart is cleared.
