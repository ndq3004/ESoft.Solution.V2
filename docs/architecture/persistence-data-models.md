# P2 persistence data models

## Orders

Aggregate: Order with OrderLines and OrderStatusHistory.

- Order: Id, CustomerId, immutable shipping-address snapshot, status, submitted/updated UTC timestamps, totals, currency and concurrency token.
- OrderLine: Id, ProductId, optional VariantId, SKU, display name, quantity, unit price, discount, tax and line total.
- OrderStatusHistory: append-only status transition with UTC timestamp.

Indexes: CustomerId + SubmittedAtUtc; status; unique Order Id.

## Inventory

Aggregates: StockItem and InventoryReservation.

- StockItem: VariantId, SKU, on-hand/reserved quantities, available computed in domain, updated UTC and concurrency token.
- Reservation: OrderId unique, status, created/released UTC and lines.
- InventoryMovement: append-only stock/reserve/release record.

The reservation transaction locks logically through serializable isolation and rejects insufficient availability.

## Payments

Aggregate: Payment with Refunds and PaymentStatusHistory.

- Payment: Id, OrderId unique, CustomerId, amount/currency, provider metadata, status, timestamps and concurrency token.
- Refund: Id, PaymentId, amount/currency, provider reference, status and timestamps.
- Status history is append-only.

No raw card number, CVV or full payment instrument is stored.

## Shipping

Aggregate: Shipment with Packages and ShipmentStatusHistory.

- Shipment: Id, OrderId unique, immutable recipient/address snapshot, carrier/service/tracking metadata, status, timestamps and concurrency token.
- Package: dimensions/weight fields reserved for later fulfillment features.
- Status history is append-only.

## Retention class

Orders, payment/refund records, inventory movements and shipment history are business/audit records and are not hard-deleted by application workflows. Exact legal retention periods remain environment/jurisdiction configuration.
