# Integration Message Conventions

## Scope

These conventions apply to asynchronous commands and events exchanged between ESoft services. Internal Application commands, Domain events and HTTP DTOs are separate model types.

## Message categories

### Command

A request for one owning service to perform an action. Use an imperative name:

- `ReserveInventory`
- `ChargePayment`
- `ShipOrder`

A command has one logical owner/handler. Retries and redelivery are expected, so command handling must become idempotent under P4.

### Integration event

A fact that has already occurred. Use a past-tense name:

- `OrderSubmitted`
- `InventoryReserved`
- `PaymentCharged`

An event may have multiple consumers. Publishers must not depend on a specific consumer existing.

## Ownership and dependencies

- Integration message types live in ESoft.Contracts, grouped by owning bounded context and major version.
- Domain projects must not reference ESoft.Contracts.
- Prefer mapping Domain events/Application results to integration messages in Infrastructure adapters.
- Consumers map integration messages to their own Application commands; they must not pass foreign message types into their Domain model.
- ESoft.Contracts contains data-only types and must not reference service projects, EF Core, MassTransit, ASP.NET Core or business-service implementations.

## Target structure

```text
ESoft.Contracts/
  Common/V1/
  Orders/V1/Commands/
  Orders/V1/Events/
  Inventory/V1/Commands/
  Inventory/V1/Events/
  Payments/V1/Commands/
  Payments/V1/Events/
  Shipping/V1/Commands/
  Shipping/V1/Events/
  Notifications/V1/Commands/
  Notifications/V1/Events/
```

## Required metadata

Every top-level message must provide or inherit transport metadata equivalent to:

| Field | Meaning |
|---|---|
| `MessageId` | Unique identifier for deduplication and diagnostics. |
| `CorrelationId` | Identifier connecting a distributed business workflow, normally the Order ID for the order saga. |
| `OccurredAtUtc` | UTC timestamp when an event occurred or a command was created. |
| `CausationId` | Optional identifier of the message/request that caused this message. |

Business identifiers such as `OrderId`, `PaymentId` and `CustomerId` remain explicit fields and must not be inferred solely from transport headers.

## Versioning

- Major version is included in the folder and CLR namespace, for example `ESoft.Contracts.Orders.V1.Events.OrderSubmitted`.
- Message file and class names do not repeat the version suffix: `OrderSubmitted.cs` defines `OrderSubmitted`, not `OrderSubmittedV1`.
- Existing V1 fields must not be removed, renamed, retyped or assigned a different meaning.
- Prefer additive optional fields when consumers can safely ignore them.
- A breaking change creates V2 and a controlled producer/consumer transition.
- Do not edit a published contract in place merely because all source code is in one repository.

## Compatibility rollout

For an active shared environment:

1. Deploy consumers capable of reading the new version.
2. Deploy the producer for the new version; dual-publish only when required and explicitly time-bounded.
3. Observe consumption and failures.
4. Retire the old consumer/version after the approved window.

For the current local/demo environment, all producers and consumers may be moved atomically to the initial V1 contracts after confirming no durable messages require the legacy type names.

The initial P1 Phase 4 migration used this atomic local/demo approach. Existing RabbitMQ queues containing the former unversioned CLR message types must be drained or purged, and unfinished Redis saga instances using the former saga CLR type must be cleared, before the updated service set is started.

## Payload rules

- Use explicit ISO currency codes for money.
- Use UTC `DateTimeOffset` timestamps.
- Use stable IDs, not display names, as references.
- Snapshot historical order fields that must not change with the current catalog.
- Do not include secrets, access tokens, passwords, raw payment-card data or unnecessary PII.
- Avoid polymorphic payloads and framework-specific types.
- Collections should be read-only in the contract shape.
- Enum evolution must be handled defensively by consumers; prefer stable string codes where cross-language compatibility matters.

## Domain event versus integration event

```text
Domain behavior
    -> Domain event (internal business language)
    -> Application/Infrastructure mapping
    -> Integration event V1 (public service contract)
    -> Broker
```

The same class must not serve as both the Domain event and integration event. Domain evolution and public compatibility have different constraints.

## Review checklist

- Is the message a command or an event, and is its name correct?
- Is the owning service clear?
- Is the namespace/version explicit?
- Are message, correlation and occurrence metadata present?
- Is the payload minimal and free of sensitive data?
- Can processing be made idempotent?
- Is the change backward-compatible?
- Are serialization and consumer contract tests included?
