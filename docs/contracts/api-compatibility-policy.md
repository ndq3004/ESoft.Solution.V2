# HTTP API Compatibility Policy

## Scope

This policy applies to public and cross-service HTTP APIs exposed by ESoft services. It does not apply to database schemas or asynchronous message contracts.

## Versioning

- Public routes use a major version in the path: `/api/v1/...`.
- Additive, backward-compatible changes remain in the current major version.
- Breaking changes require a new major version such as `/api/v2/...`.
- A version is a contract boundary, not an implementation or deployment version.
- Every published version must be represented in OpenAPI.

## Models

- HTTP request/response DTOs live at the API boundary, initially under `API/Contracts/V1`.
- Controllers map HTTP DTOs to Application commands/queries and map Application results to HTTP responses.
- HTTP DTOs must not contain Domain entities, EF entities, MassTransit messages, repository interfaces, or infrastructure types.
- Application and Domain projects must not reference HTTP contract types.
- A separate `*.Contracts` project is created only when multiple .NET consumers genuinely need a shared compiled contract. Frontend clients should prefer OpenAPI-generated types/clients.

The initial V1 DTOs are implemented inside each API under `Contracts/V1`. This keeps transport contracts at the edge without introducing shared compiled-model coupling between services.

## Backward-compatible changes

Normally allowed within an existing major version:

- Add an optional request property with a safe default.
- Add a response property that clients may ignore.
- Add a new endpoint.
- Add an optional filter or sort value.
- Add a new error code without changing the meaning of existing status codes.

All additive changes still require contract tests and updated OpenAPI documentation.

## Breaking changes

Require a new major API version or an explicit migration period:

- Remove or rename an endpoint, property or enum value.
- Change a property's type, format, required status or semantic meaning.
- Change identifier meaning or format.
- Change a successful status code in a way that breaks existing clients.
- Replace a collection shape or pagination contract.
- Make validation stricter for requests that were previously accepted, unless required to fix a security or data-integrity defect.

## Error contract

- APIs return RFC Problem Details-compatible responses for errors.
- Error responses include `status`, `title`, a stable machine-readable error identifier, and a trace/correlation identifier.
- Validation errors include errors keyed by input field.
- Stack traces, credentials, connection strings, tokens and sensitive personal data must never be returned.

## Deprecation

Before removing a public API version:

1. Publish the replacement contract.
2. Announce and document the deprecation window.
3. Measure usage of the deprecated version.
4. Migrate first-party consumers.
5. Remove the version only after the approved compatibility window.

## Review checklist

- Does the endpoint use `/api/v{major}`?
- Is the request/response an HTTP DTO rather than a Domain object?
- Is the change additive or breaking?
- Is OpenAPI updated?
- Are status codes and Problem Details documented?
- Are authorization requirements documented, even if P3 implementation is pending?
- Are contract/integration tests updated?
- Can the previous first-party client continue to operate during rollout?
