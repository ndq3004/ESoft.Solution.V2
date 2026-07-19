# Testing Strategy

## Test Layers

### Unit Tests

Cover health priority evaluation, case-insensitive payload parsing, effective path resolution, configuration validation/migration, uptime calculation, process state transitions, command enablement, Swagger grouping/reference handling, and error mapping.

### Integration Tests

Use temporary directories, a local in-process HTTP server, and a dedicated harmless test executable to cover:

- Health success, degradation, timeout, invalid JSON, and response-size limits.
- OpenAPI loading, parsing, caching, and invalidation.
- Atomic configuration read/write, corruption recovery, import, and migration.
- Process start, output capture, readiness, immediate exit, graceful stop, tree kill, and cleanup.

Integration tests must never target a real developer service or terminate by process name.

### UI Tests

Cover startup, overview rendering, environment switch, add/edit/delete service, manual refresh, lifecycle buttons, Health/Swagger navigation, validation, and exit with owned child services.

## Required Edge Cases

- Duplicate IDs/names and invalid URLs.
- Missing executable/working directory.
- Slow readiness and startup timeout.
- Stop requested repeatedly or while Starting.
- User exits during refresh/start/stop.
- Process exits independently.
- Healthy external service with no owned process.
- Corrupted/newer-version configuration.
- Large or cyclic OpenAPI schemas.
- One failing service among successful services.

## Test Design

- Use deterministic clocks and delay abstractions for timers, uptime, and retries.
- Use fakes for application-layer ports and real adapters only in integration tests.
- Avoid fixed sleeps; wait for observable states with bounded timeouts.
- Tests own every process they start and clean it up in `finally`/fixture disposal.
- Run unit tests on every change; run integration and UI suites in CI according to platform support.

## Release Gate

- All required tests pass.
- No owned test process remains after the suite.
- Windows x64 smoke test covers launch, refresh, start/stop test service, and clean exit.
- Critical safety invariants have regression tests.

