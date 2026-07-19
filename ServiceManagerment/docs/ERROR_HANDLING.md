# Error Handling

## Principles

- A single service failure must not crash or block the application.
- User messages explain impact and recovery; logs hold technical details.
- Preserve inner exceptions and attach correlation IDs at operation boundaries.
- Cancellation is distinct from failure.
- Never silently ignore exceptions.

## Categories

- `ConfigurationError`
- `ValidationError`
- `HealthCheckError`
- `SwaggerLoadError`
- `ProcessStartError`
- `ProcessStopError`
- `FileAccessError`
- `UnexpectedError`

## Result Pattern

Expected operational failures return a typed result containing category, user-safe message, correlation ID, service ID when applicable, and retryability. Exceptions are reserved for unexpected or boundary failures and are translated once at the boundary.

## UI Behavior

- Inline messages: field validation and per-service errors.
- Toasts: transient non-critical failures and completed actions.
- Dialogs: destructive-action failures, import replacement, and recovery decisions.
- Global handler: log unexpected exceptions and show a correlation ID without a stack trace.
- Retain the last successful health/Swagger display when a new refresh fails.

## Retry

Use bounded retries with jitter only for transient HTTP failures where retry remains within the operation timeout. Do not retry:

- Invalid configuration
- Invalid Swagger JSON
- Missing executable or directory
- Unauthorized responses unless credentials were refreshed
- User cancellation
- Process start after a process may already have been created

## File Recovery

Atomic writes preserve the previous valid file. A corrupted configuration is quarantined/backed up and never automatically overwritten before the user can recover or reset it.

## Logging Severity

- Information: expected lifecycle transitions and successful operations.
- Warning: recoverable service failures, parse fallback, and forced process kill.
- Error: failed user operation or unexpected boundary exception.
- Fatal: unrecoverable application startup/shutdown failure only.

