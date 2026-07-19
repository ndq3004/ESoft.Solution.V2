# Health Check Specification

## Request

```text
GET {BaseUrl}{EffectiveHealthPath}
```

Use the service override when configured; otherwise use the global path. Requests use `IHttpClientFactory`, the effective timeout, and cancellation. No request body is sent.

## Result Model

- `ServiceId`
- `Status`: Healthy, Degraded, Unhealthy, or Unknown
- `HttpStatusCode`
- `ResponseTimeMs`
- `CheckedAtUtc`
- `ErrorType` and user-safe `ErrorMessage`
- `RawResponse` with a configured size limit
- `TotalDuration`
- `DependencyChecks`

## Evaluation Priority

1. Connection failure or timeout -> Unhealthy.
2. Explicit payload status Unhealthy -> Unhealthy.
3. Explicit payload status Degraded -> Degraded.
4. Non-success HTTP status -> Unhealthy.
5. Successful response at or above `DegradedResponseTimeMs` -> Degraded.
6. Explicit Healthy or otherwise successful HTTP response -> Healthy.

Cancelled checks do not overwrite the last result and do not affect uptime.

## Payload Parsing

- Parse JSON case-insensitively.
- Recognize `status`, `totalDuration`, `duration`, `entries`, and `checks`.
- Preserve unknown fields in raw response without treating them as failure.
- Dependency entries may contain status, duration, description, data, exception/error, and tags.
- Malformed JSON on a successful response falls back to HTTP-based status and records a parse warning.
- Enforce response-body and nesting limits to protect the UI.

## Parallel Refresh

- Check enabled services only.
- Limit concurrency with `MaxParallelHealthChecks`.
- Prevent overlapping full refresh cycles.
- Isolate per-service errors.
- Apply results after all requests complete or are cancelled, while retaining usable prior data.

## Session Uptime

For the MVP:

```text
uptime % = completed Healthy or Degraded checks / all completed checks * 100
```

Unknown and cancelled checks are excluded. Counters reset on application restart and when the active environment changes. No historical database is required.

## Process and Health Independence

- Running process plus unhealthy endpoint means Running/Unhealthy.
- No owned process plus healthy endpoint may represent an externally started service.
- Health failure must never automatically trigger process termination.

