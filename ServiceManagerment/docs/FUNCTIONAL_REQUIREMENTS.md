# Functional Requirements

Each requirement is testable. Unless stated otherwise, failures must be isolated to the affected service.

## FR-001 Application Startup

**Description:** Load the active environment profile, global settings, and configured services at startup.

**Preconditions:** The application-data directory is accessible.

**Main flow:** Load and validate configuration, populate navigation, initialize unknown runtime states, and start auto-refresh when enabled.

**Error flow:** If configuration is missing, create a valid default. If corrupted, do not overwrite it; show recovery options and log a correlation ID.

**Acceptance criteria:** The window remains responsive and displays either valid services or a clear recovery state.

## FR-002 Health Check

**Description:** Check every enabled service using its effective health URL.

**Main flow:** Execute requests within the configured concurrency limit, parse results, and atomically apply a completed snapshot to the UI.

**Error flow:** Timeout, connection, parse, and HTTP errors become per-service results.

**Acceptance criteria:** Disabled services are not called; one failure does not cancel unrelated checks.

## FR-003 Manual Refresh

The Refresh command starts one full health cycle. If a cycle is active, another one is not started. The UI exposes progress and completion time.

## FR-004 Automatic Refresh

The user can select Off, 10 seconds, 30 seconds, 1 minute, or 5 minutes. A tick is skipped while another cycle is active. A changed interval takes effect without restart.

## FR-005 Start Service

**Preconditions:** The service is enabled, locally manageable, valid, and has no owned active process.

**Main flow:** Start the configured executable without a shell, capture output, track ownership, poll health until ready, then mark Running.

**Error flow:** Invalid command, immediate exit, cancellation, or timeout results in Failed with diagnostic output.

**Acceptance criteria:** Duplicate Start requests cannot create duplicate owned processes.

## FR-006 Stop Service

Only a process started and tracked by this application may be stopped. Attempt graceful termination, wait for the configured timeout, then kill the owned process tree if required. Repeated Stop commands are idempotent.

## FR-007 Application Shutdown

Stop timers, cancel background operations, stop all owned child processes, await cleanup, persist valid settings, flush logs, and exit. Unowned processes are never terminated.

## FR-008 Swagger Viewer

Load the selected service's effective OpenAPI URL, parse supported documents, group endpoints by tag, and render a read-only native view. Try It Out is out of scope.

## FR-009 Service Configuration

The user can add, edit, delete, enable, disable, and reorder services. Validation occurs before persistence. Accepted changes take effect immediately.

## FR-010 Import and Export

Export a complete versioned JSON configuration. Import into a temporary model, validate it, show errors, and replace active configuration only after successful validation and confirmation.

## FR-011 Environment Profiles

The user can switch among Development, UAT, and Production profiles. Switching cancels in-flight profile operations, clears profile-specific runtime caches, rebuilds navigation, and refreshes enabled services.

## FR-012 Service Details

Selecting a service opens Overview, Health, and Swagger tabs and retains the selected service while navigating within its details.

## FR-013 Session Uptime

Uptime is `successful completed checks / total completed checks * 100` for the current application session. Cancelled checks are excluded.

## FR-014 Process Output

Capture bounded standard output and error for owned processes. Output can be inspected for diagnosis and is cleared when the tracked process record is removed.

## FR-015 Configuration Persistence

Persist settings atomically in the user application-data directory. A failed write leaves the previous valid file intact.

## FR-016 Process Logs

The user can open Logs beside Settings and observe timestamped lifecycle, stdout, and stderr entries for Start and Stop operations. The view supports service filtering and live auto-scroll. Failed or ignored lifecycle requests must explain the reason in the log. Log display must not block process output readers or the UI thread.

## FR-017 Development Launch URL Discovery

When loading configuration, the application must update each Development service's Base URL from the corresponding project's `Properties/launchSettings.json`. It must select an HTTP URL from a `Project` launch profile. When process fields are empty, it must also configure `dotnet run --project {ProjectFile} --launch-profile {ProfileName}` and the project working directory. Changed settings are persisted atomically; non-Development environments, unresolved services, and explicit process overrides remain unchanged.
