# Commerce primitives and calculation ownership

## Canonical identifiers

- `ProductId` identifies catalog content and lifecycle.
- `VariantId` identifies a sellable pricing/inventory unit and is required for reservation.
- `SKU` is uppercase, maximum 100 characters, and may contain letters, digits, `-`, `_` and `.`.
- Products owns the ProductId/VariantId/SKU mapping. Inventory stores the same identifiers but rejects a command when the tuple does not match one stock item.

## Money

`ESoft.Commerce.Primitives.Money` is immutable and always contains an ISO 4217 currency. Arithmetic across different currencies throws. Calculations use `MidpointRounding.AwayFromZero`.

Currency scale:

- JPY, KRW, VND: 0 decimal places.
- BHD, JOD, KWD, OMR, TND: 3 decimal places.
- Other accepted three-letter currency codes: 2 decimal places.
- SQL monetary columns remain `decimal(19,4)` so persistence does not lose supported precision.

Currency conversion is not implicit. A future FX capability must provide an explicit rate, source, timestamp and rounding result.

## Price ownership

Products owns base price and returns an effective-dated quote containing:

- ProductId, VariantId and SKU.
- Display name.
- Unit price and currency.
- Price version.
- Calculation timestamp.

Cart stores this quote as an estimate. Orders obtains a new quote directly from Products and snapshots it; values supplied by Cart or the client are not authoritative. Payment and refund amounts derive from the stored order/payment snapshot.

## Calculation flow

1. Client sends ProductId, optional VariantId and Quantity.
2. Product selects the sellable variant and price effective at the supplied UTC timestamp.
3. Cart or Orders validates a single currency and applies shared rounding.
4. Promotions evaluates a subtotal with explicit currency and calculation timestamp.
5. Orders snapshots unit price, price version, discounts, tax, shipping inputs and final totals before publishing `OrderSubmitted`.
6. Inventory reserves the exact ProductId/VariantId/SKU tuple.

Tax and shipping calculators are not yet authoritative services in the current feature surface. Until introduced, their values are explicit zero inputs and clients cannot supply them as payable totals.
