# P1 verification

P1 establishes service ownership, versioned HTTP and integration contracts, common validation and RFC 7807 error responses, and a single web entry point.

## Implemented baseline

- `ESoft.Products` owns catalog data and exposes `GET /api/v1/products` and `GET /api/v1/products/{id}`. Its in-memory repository is deliberately temporary; persistence belongs to P2.
- CRM no longer owns a Product entity/table or PIM/Graph-user client code.
- Public API request/response types live under `API/Contracts/V1`; integration messages use `ESoft.Contracts.<Context>.V1` namespaces with clean class names.
- APIs use the shared exception/validation foundation, returning Problem Details with `traceId` and `correlationId`.
- `ESoft.Gateway` routes browser traffic and owns CORS. The React client no longer imports demo catalog data or calls Products directly.
- `ESoft.P1.Tests` checks Orders layer isolation, integration-contract naming/versioning, and Products API behavior.

## Intentionally deferred

- Durable repositories, schema design and EF migrations: P2.
- Entra External ID or Cognito, authentication and complex authorization policies: P3.
- Outbox/inbox, idempotency and production-safe saga operations: P4.
