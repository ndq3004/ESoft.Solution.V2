# Feature 7 operations

## Telemetry

Wishlist endpoints use the service's existing OpenTelemetry `ESoft.Api` source. Record request outcome and duration using route-level attributes; never include customer email, product names, or wishlist contents in logs or metric dimensions. Dependency failures from Products, Cart, and Notifications remain classified as dependency errors.

## Migrations and rollback

Apply CRM migrations in order, first `Feature7Wishlists`, then `Feature7MoveToCartReceipts`, then `Feature7WishlistAlerts`. Each migration is additive. To roll back before release, stop CRM traffic, restore the database backup, and redeploy the previous CRM version; do not delete wishlist tables from a live database because receipts and outbox rows are audit/idempotency state.

## Retention and deletion

Wishlist items are customer-owned data and must be removed with the customer deletion workflow. Move receipts, event receipts, and notification outbox records are operational records; retain them for the platform audit/ retry window, then purge by age with the normal CRM retention job. Purges must not remove unprocessed notification outbox rows.

## Verification

Run `dotnet test tests/ESoft.Feature7.Tests/ESoft.Feature7.Tests.csproj`, `dotnet build ESoft.CRM/ESoft.CRM.API/ESoft.CRM.API.csproj`, and `npm run build` from `ESoft.Web`. The acceptance smoke flow is: authenticate, create/open a list, save a concrete variant, refresh, enrich price/availability, move to cart, and remove the saved item.
