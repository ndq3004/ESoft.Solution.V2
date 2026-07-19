# ESoft Context Map

## Purpose

This document records allowed dependencies between ESoft bounded contexts. It defines communication direction, not deployment topology or database design.

## High-level flow

```text
ESoft.Web
    |
    v
ESoft.Gateway (planned)
    |-- Identity/CIAM
    |-- CRM
    |-- Products
    |-- Search
    |-- Cart
    |-- Orders
    `-- Promotions

Orders --commands/events--> Inventory
Orders --commands/events--> Payments
Orders --commands/events--> Shippings
Orders --commands/events--> Notifications

Products ----events-------> Search
Inventory ---events-------> Search
Promotions --evaluation---> Cart/Checkout/Orders

Business services --events--> Notifications --> SignalR/email/SMS adapters
```

## Synchronous dependencies

Synchronous calls are allowed when an immediate answer is required to complete the current user interaction. They must use a documented, versioned HTTP contract through an application port/client adapter.

| Consumer | Provider | Purpose | Restriction |
|---|---|---|---|
| Gateway | Public APIs | Route browser requests | No business logic in Gateway. |
| Cart | Products | Validate product/variant sellability and show current catalog data | Cart must tolerate temporary provider failure and must not persist Products domain objects. |
| Cart | Promotions | Estimate eligible discounts | Final totals are recalculated during checkout. |
| Checkout/Orders | Products/Pricing | Resolve authoritative product snapshot and price | Client price is never authoritative. |
| Orders | CRM | Resolve an authorized customer/address snapshot when required | Orders stores a snapshot; it does not join the CRM database. |
| Search API | Search projection | Serve search/filter/sort requests | Search results are eventually consistent and are not authoritative for checkout. |

## Asynchronous dependencies

Asynchronous communication is preferred for cross-service state changes and derived projections.

| Publisher | Consumer | Message purpose |
|---|---|---|
| Orders | Inventory | Reserve or release stock for an order. |
| Inventory | Orders saga | Report reservation success/failure/release. |
| Orders | Payments | Charge or refund an order payment. |
| Payments | Orders saga | Report payment charge/failure/refund. |
| Orders | Shippings | Request fulfillment/shipment. |
| Shippings | Orders saga | Report shipment completion/failure/tracking changes. |
| Orders | Notifications | Request order lifecycle notifications. |
| Products | Search | Project product/variant publication and catalog changes. |
| Inventory | Search | Project stock-availability changes. |
| Promotions | Search/Cart projections where needed | Project public promotion eligibility metadata only. |

## Forbidden dependencies

- A service must not reference another service's Infrastructure project.
- A service must not query or mutate another service's database/schema.
- A Domain project must not reference HTTP contracts, MassTransit contracts, ASP.NET Core, EF Core, or another service's Domain project.
- Public APIs must not expose persistence entities or domain aggregates directly.
- Search, Gateway, SignalR and ServiceManagerment must not become authoritative business-data stores.
- ESoft.Identity must not duplicate credentials owned by the selected external CIAM provider.

## Model boundaries

```text
HTTP Request/Response DTO
        | explicit mapping
        v
Application Command/Query/Result
        | invokes
        v
Domain Aggregate/Entity/Value Object
        | explicit mapping in adapter
        v
Persistence Model or Integration Message
```

Application commands and results are internal use-case models. They are not public HTTP contracts. Integration messages are public between services and require independent compatibility rules.

## Consistency expectations

| Data | Consistency |
|---|---|
| Order aggregate changes | Strong within the Orders transaction boundary. |
| Inventory reservation | Eventually consistent across Orders and Inventory; coordinated by saga. |
| Payment and shipping state | Eventually consistent across service boundaries. |
| Search results | Eventually consistent derived projection. |
| Cart totals | Estimate until server-side checkout revalidation. |
| Order/payment snapshots | Immutable historical record after acceptance, except explicit lifecycle fields. |

## Transitional exceptions

The current code includes direct references and in-memory implementations that do not yet meet this map. They may remain only until their assigned P1/P2 phase is implemented. A transitional exception must not be treated as the target architecture.
