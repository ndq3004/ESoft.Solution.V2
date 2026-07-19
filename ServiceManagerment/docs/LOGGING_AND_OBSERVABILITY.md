# Logging and Observability

## Logging

Use Serilog with structured events and rolling files in the user application-data directory.

The desktop application also exposes a live, session-scoped Logs window. The Logs button is located beside Settings. This view shows process lifecycle events plus captured child-process stdout and stderr, enabling users to observe Start and Stop behavior immediately.

Required properties where applicable:

- `Timestamp`, `Level`, `Message`
- `CorrelationId`, `ServiceId`, `Environment`
- `Operation`, `ProcessId`, `DurationMs`
- `HttpStatusCode`, `ErrorType`, `ExitCode`

## Important Events

- Application startup, configuration version, and shutdown outcome.
- Environment switch and configuration changes without secret values.
- Health refresh start/completion summary and per-service failures.
- Process start, readiness, exit, graceful-stop result, and force-kill fallback.
- Swagger fetch/parse/cache result.
- Unexpected exceptions and global handler activation.

## Data Protection

Never log authorization headers, access tokens, passwords, cookies, secret environment values, complete sensitive response bodies, or imported configuration verbatim. Bound captured process output and raw response data; apply redaction before sinks.

## Retention and Access

- Default to daily rolling files with size and count limits.
- Logging failure must not crash the application.
- Provide an Open Log Folder action; do not automatically upload logs.
- Diagnostic export is a future feature and must require user review.
- The in-app process log retains the latest 2,000 entries in memory and resets when the application exits.

## Future Metrics

- Health duration and status counts.
- Service startup/shutdown duration.
- Current owned process count.
- Failed startup and forced-kill counts.
- Swagger load/parse duration and document size.

OpenTelemetry, Prometheus, and remote log export are out of MVP scope but should be addable through adapters.
