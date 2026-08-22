# Feature 4.1 — Reliable Order Workflow Demonstration: implementation plan

**Status:** In progress. Feature 4 accepts an immutable Order and publishes `OrderSubmitted` through the Orders transactional outbox. Deterministic adapters, durable terminal Saga states, workflow status UI/API, and in-memory success/compensation coverage are implemented. Provisioned SQL Server/RabbitMQ verification remains pending.

## Scope and boundary

Feature 4.1 proves the order workflow end-to-end using the same reliable mechanisms intended for production: transactional outbox, idempotent consumers/inbox, durable state, correlation IDs, Saga orchestration, retries, timeouts and compensation.

Owners remain separate: Orders owns the Saga and Order state; Inventory owns stock/reservations; Payments owns authorization/capture/refund records; Shippings owns shipment records. No consumer writes another service's database.

## Recommended decisions

- Keep the existing versioned contracts and MassTransit transport. Each message carries a stable message ID, correlation ID, aggregate/order ID and occurred-at UTC.
- Use deterministic local payment and shipping adapters for the demonstrator, controlled by explicit test/demo settings rather than client input.
- Every command consumer records an inbox receipt before or together with its local outcome, publishes its next event through its own outbox, and safely ignores duplicate deliveries.
- The accepted Order ID is the primary business correlation; a trace/correlation ID follows the entire request and message chain.
- Implement a visible success path and one intentional payment-or-shipping failure path. Do not simulate failure by directly editing another service's database.

## Task checklist

### 1. Establish the demonstrator topology and contracts

- Inventory consumes `ReserveInventory`; Payments consumes payment authorization; Shippings consumes shipment creation; Orders consumes the resulting events.
- Review and version every command/event payload so it contains only data owned by the sender plus immutable Order snapshots needed by the receiver.
- Add explicit demo configuration for deterministic success and one controlled failure scenario.
- **Happy-path proof:** publish one `OrderSubmitted` and observe a correlated reserve command through the Orders outbox.

### 2. Complete Inventory reservation reliability

- Apply/verify durable Inventory migrations, stock concurrency protection, reservation state/history and unique order reservation rules.
- Persist inbox receipt and reservation result atomically; publish `InventoryReserved` or `InventoryReservationFailed` through Inventory’s outbox.
- Make duplicate reserve/release commands idempotent and ensure release restores only the matching reservation.
- **Happy-path proof:** one order reserves the requested SKU once and publishes one reservation event.

### 3. Complete deterministic Payments reliability

- Persist payment authorization/refund lifecycle, inbox receipt, idempotency key and immutable amount/currency snapshot.
- Consume the Order payment command, publish `PaymentAuthorized` or `PaymentFailed` through the Payments outbox.
- Supply a local deterministic adapter that can authorize normally and deliberately reject a configured scenario.
- **Happy-path proof:** a reserved order has exactly one authorized payment record and one outgoing event.

### 4. Complete deterministic Shipping reliability

- Persist shipment creation/state/history, inbox receipt and unique Order-to-shipment relation.
- Consume the shipping command and publish `ShipmentCreated` or `ShipmentFailed` through Shipping’s outbox.
- Use a deterministic local carrier adapter and produce a demo tracking reference.
- **Happy-path proof:** an authorized order has exactly one shipment record and shipment-created event.

### 5. Finalize Orders Saga transitions and compensations

- Drive the Saga from `OrderSubmitted` through inventory, payment and shipping success states to completion.
- On payment failure/timeout release Inventory; on shipping failure/timeout refund payment then release Inventory; persist status transitions and deadlines.
- Ensure recovery worker resumes overdue workflow state without creating duplicate commands.
- **Happy-path proof:** one accepted Order reaches completed status with correlated Inventory, Payment and Shipment records.

### 6. Add observability and operator views

- Expose read-only order workflow/timeline details: Order status, Saga state, correlation ID, event/command IDs and audit events.
- Provide controlled local diagnostics for inbox/outbox/retry/dead-letter state without exposing secrets or permitting data mutation.
- Add a Web order-confirmation/status timeline that refreshes or polls safely.
- **Happy-path proof:** a user can navigate from accepted Order ID to its completed status timeline.

### 7. Verify success, duplicate delivery and compensation demonstrations

- Add happy-path integration coverage spanning the provisioned service databases and RabbitMQ.
- Add one duplicate-delivery assertion per consumer and one intentional failure path showing the documented compensation sequence.
- Verify that the original idempotency key returns the original accepted Order and does not add another outbox message.
- Document local setup, correlation lookup and exact manual steps for both demonstrations.
- **Happy-path proof:** success run completes and a configured failure run ends in compensated state with Inventory released.

## Completion criteria for Feature 4.1

A Web-submitted Order can be followed by Order ID/correlation ID from acceptance through inventory reservation, payment authorization and shipment creation to completion. A deliberately failed payment or shipment follows durable, idempotent compensation. Operators can inspect the Saga, inbox/outbox and audit trail without cross-service database writes.

## Demonstration

Follow `docs/implementations/Feature4.1-demo.md` for the repeatable provisioned success and shipping-compensation runs. Automated preflight coverage is in `tests/ESoft.P4.Tests/WorkflowDemonstrationTests.cs`.
