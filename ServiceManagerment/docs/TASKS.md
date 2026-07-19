# Implementation Tasks

Each task is complete only when code, relevant tests, error handling, cancellation, and documentation are included.

## Phase 1 - Foundation

- [ ] Create Domain, Application, Infrastructure, Desktop, and Tests projects.
- [ ] Configure dependency rules, nullable analysis, warnings-as-errors, and formatting.
- [ ] Add dependency injection, Serilog, application lifetime, and global error boundary.
- [ ] Build the Avalonia shell, navigation, dark theme resources, and status tokens.

**Exit criteria:** The app launches, navigates among placeholder pages, logs startup/shutdown, and passes architecture checks.

## Phase 2 - Configuration

- [ ] Define versioned configuration models and effective-setting resolution.
- [ ] Implement validation, migration, platform paths, atomic save, backup, and recovery.
- [ ] Implement environment selection and immediate configuration reload.
- [ ] Build General/Environment/Service Settings UI.
- [ ] Implement add, edit, delete, enable/disable, reorder, import, and export.

**Exit criteria:** Invalid data cannot replace valid active configuration; accepted changes survive restart.

## Phase 3 - Health Monitoring

- [ ] Implement HTTP client, result model, parser, response limits, and status priority.
- [ ] Implement bounded parallel checking and refresh gate.
- [ ] Implement manual and automatic refresh with cancellation.
- [ ] Implement current-session uptime counters.
- [ ] Build summary cards, service table, and Health tab.

**Exit criteria:** A mixed set of healthy, slow, failing, malformed, and disabled fixtures produces correct independent results without UI blocking.

## Phase 4 - Process Management

- [ ] Define process states, tracked record, per-service lock, and ownership registry.
- [ ] Implement safe start with separate executable/arguments and output capture.
- [ ] Implement readiness polling, timeout, immediate-exit handling, and duplicate-start prevention.
- [ ] Implement platform graceful-stop adapters and owned-tree kill fallback.
- [ ] Implement exit events, bounded output buffers, disposal, and app shutdown cleanup.

**Exit criteria:** Tests prove the app never kills unowned processes and leaves no owned fixture process after Stop or application exit.

## Phase 5 - Service Details and Swagger

- [ ] Build Service Overview tab and lifecycle controls.
- [ ] Implement OpenAPI loader, parser/normalizer, cache, invalidation, and limits.
- [ ] Build virtualized/collapsible endpoint and schema views.
- [ ] Implement unavailable, unauthorized, invalid, large, and cancelled states.

**Exit criteria:** Supported documents render read-only without Try It Out or UI freeze.

## Phase 6 - Quality and Release

- [ ] Complete unit, integration, and critical UI tests.
- [ ] Verify accessibility, keyboard flow, minimum window size, and long-content handling.
- [ ] Add Windows x64 publish profile, default template, checksums, notices, and release notes.
- [ ] Run clean-machine smoke test and upgrade/configuration preservation test.

**Exit criteria:** The release checklist in `PACKAGING_AND_RELEASE.md` passes.

