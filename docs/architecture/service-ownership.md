# ESoft Service Ownership

## Status

Accepted as the initial ownership baseline for prerequisite P1. Storage design, authentication implementation, authorization policies, and reliable messaging are handled by later prerequisites.

## Rules

1. Each business capability has exactly one authoritative owner.
2. Only the owning service may write its authoritative data.
3. A service must not query or update another service's database or schema directly.
4. Cross-service reads use a documented HTTP contract, a local projection built from integration events, or an approved composition layer.
5. Cross-service state changes use versioned commands/events where asynchronous processing is appropriate.
6. HTTP DTOs, domain models, persistence entities, and integration messages are separate models with explicit mappings.
7. The public web application reaches backend services through the future ESoft Gateway. Direct browser-to-service calls are transitional only.

## Ownership matrix

| Capability | Authoritative owner | Owned business data | Notes |
|---|---|---|---|
| Authentication and token issuance | External CIAM provider (Microsoft Entra External ID or Amazon Cognito; provider decision pending) | Credentials, authentication methods, external subject identifiers, token sessions | ESoft will not implement a custom authorization server. |
| Application identity mapping | ESoft.Identity | Mapping between external subject and internal customer/staff ID; identity lifecycle integration metadata | Must not store or verify local passwords after external CIAM integration. |
| Customer profile and address book | ESoft.CRM | Customer profile, addresses, preferences, consent references | Authentication credentials are not customer-profile data. |
| Product catalog | ESoft.Products | Product, variant, SKU, category, brand, attributes, images, publication status | CRM must not expose an authoritative Product endpoint or Product table. |
| Product discovery/search | ESoft.Search | Search documents, facets, ranking metadata and read projections | Search is derived from catalog/inventory/review events and is not the source of truth. |
| Inventory | ESoft.Inventory | Stock item, on-hand quantity, available quantity, reservation and inventory movement | Reservation is against a variant/SKU, not a generic product only. |
| Shopping cart | ESoft.Cart | Cart, cart item and guest-to-customer cart association | Price and availability in a cart are estimates and must be revalidated. |
| Order lifecycle | ESoft.Orders | Order, order-line snapshot, totals snapshot, order state and state history | Owns orchestration of the order workflow; does not own payments or shipments. |
| Pricing and promotions | ESoft.Promotions initially; split ESoft.Pricing later if complexity requires it | Promotion, coupon, eligibility rule and discount evaluation | Base/catalog price ownership must be finalized with P5. Orders store calculated snapshots. |
| Payment and refund | ESoft.Payments | Payment attempt, provider reference, payment state and refund | Must not store raw card data. CRM demo payment is not authoritative. |
| Shipping and tracking | ESoft.Shippings | Shipment, package, carrier reference and tracking state | Customer/order addresses used for shipment are immutable snapshots. |
| Notification | ESoft.Notifications | Notification request, delivery attempt, template reference and delivery state | Other services request notifications; they do not send email/SMS directly. |
| Realtime client delivery | ESoft.SignalR | Connection/subscription state and transient realtime delivery state | Does not own order, notification or customer business data. |
| Public API routing | Future ESoft.Gateway | Route and edge-policy configuration only | Gateway does not own business data or business rules. |
| Local service operations | ServiceManagerment | Local process/health-tool configuration | Internal development tool; not a public gateway or business service. |

## Current code conflicts and transition status

- CRM Product, Payment and Graph User endpoints were removed from the public surface in P1 Phase 2. Supporting internal code remains pending later cleanup where references permit.
- `ESoft.CRM.Persistence/WriteDbContext.cs` contains a Product set even though ESoft.Products is the catalog owner.
- The Products and SignalR Weather Forecast templates were removed in P1 Phase 2. A real Products HTTP contract is pending the HTTP-contract phase.
- Public local credential registration/verification was removed from `ESoft.Identity.API` in P1 Phase 2. Its temporary internal password implementation remains pending replacement during P3.
- Existing public controllers were moved to explicit `API/Contracts/V1` request/response DTOs in P1 Phase 3. Internal Application/Domain return types remain behind controller mappings.
- Order workflow messages were moved to bounded-context V1 contracts in P1 Phase 4. Orders Domain/Application no longer reference MassTransit or public integration DTOs; Infrastructure owns the saga and transport mapping.
- ESoft.Web calls the Products service directly and uses demo product data. This remains transitional until the Gateway and Product API contracts exist.

## Ownership decisions still open

| Decision | Required by | Current direction |
|---|---|---|
| Entra External ID versus Amazon Cognito | P3 implementation | Prefer Entra for the current .NET/Azure-oriented stack, but keep P1 provider-neutral. |
| Base price owner: Products or a separate Pricing service | Before P5 completion | Products may own base price initially; Promotions owns discount rules. |
| Separate Customer service name versus retaining CRM name | Before public API stabilization | Retain current project names during P1 unless a rename is explicitly approved. |
| Search indexing mechanism | Feature 2 | Search owns only a derived projection, regardless of selected technology. |

## Definition of done for this ownership baseline

- Every capability in Requirements.md has one named owner.
- Data that a service owns and explicitly does not own is documented.
- Known ownership violations in the current code are listed for later P1 phases.
- External authentication ownership is separated from ESoft customer/profile ownership.
- No database design is implied by this document; physical persistence remains P2.
