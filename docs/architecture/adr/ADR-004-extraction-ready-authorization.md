# ADR-004: Local-first, extraction-ready authorization

- Status: Accepted
- Date: 2026-07-25

## Decision

Introduce a provider-neutral `IAuthorizationDecisionService` boundary and stable
action/resource contracts. Keep authorization evaluation in-process initially.
Do not create a remote authorization service until rule volume, tenant-specific
policies, relationship complexity or independent policy deployment justifies its
operational cost.

Domain code does not reference the authorization abstraction. API/application
boundaries construct minimal decision requests from validated identity and trusted
resource data.

## Rationale

- Current rules do not justify a new network dependency.
- The abstraction prevents controllers from depending on a future engine.
- Entra and Cognito remain interchangeable identity providers.
- A future OPA, OpenFGA, Cedar or custom adapter can implement the same interface.
- Business invariants remain with their owning bounded context.

## Consequences

- P3 behavior remains unchanged through P3.1 Phases 1–2.
- Phase 3 introduced the local fail-closed evaluator.
- Phase 4 adapted ASP.NET policies to the decision service.
- Phase 5 standardized non-PII resource references and factories.
- Remote availability, caching, telemetry and audit hardening belong to P6.
- P3.1 defines a disabled-by-default local cache and deterministic cache keys;
  distributed cache and invalidation operations remain P6 concerns.
- Enabling `Remote` without an installed adapter is a startup error, never a silent
  fallback.
