# ADR-002: Database per service and migration workflow

## Status

Accepted for P2.

## Decision

Orders, Inventory, Payments and Shipping each own an independent SQL Server database, connection string, `DbContext`, migration history and database credential. A service must not query or mutate another service database.

Domain projects remain persistence-ignorant. EF Core contexts, configurations and repository implementations live in each service's Infrastructure boundary.

Schema changes are committed EF Core migrations. APIs/workers do not automatically migrate production databases during startup. Delivery uses an explicit migration bundle/job before application rollout.

Long-running data changes use versioned, restartable jobs with checkpoints. Rollout follows expand, backfill, switch and contract. Manual production SQL is reserved for an audited break-glass procedure.

## Concurrency

- Aggregate updates use optimistic concurrency tokens.
- Business uniqueness is enforced with unique indexes.
- Inventory reservation uses a serializable transaction plus concurrency tokens so stock cannot become negative.
- Application validation improves errors but does not replace database constraints.

## Consequences

- Local development needs four databases, but a single SQL Server container may host them.
- Cross-service reporting requires projections or a reporting store rather than cross-database joins.
- P4 will add outbox/inbox reliability without changing database ownership.
