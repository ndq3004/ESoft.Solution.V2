# Architecture Decisions

## ADR-001 - Avalonia UI

**Status:** Accepted  
**Decision:** Use Avalonia UI with FluentAvalonia for the desktop client.  
**Reason:** Cross-platform .NET/XAML support and a native desktop experience.  
**Consequence:** Platform behavior and packaging still require per-platform testing.

## ADR-002 - MVVM and Clean Architecture

**Status:** Accepted  
**Decision:** Use CommunityToolkit.Mvvm within Clean Architecture boundaries.  
**Reason:** Separate UI state from process, file, and HTTP behavior.  
**Consequence:** Infrastructure access is exposed through application ports and wired in the composition root.

## ADR-003 - Native OpenAPI Rendering

**Status:** Accepted  
**Decision:** Parse OpenAPI and render it with Avalonia controls.  
**Reason:** Avoid an embedded browser and keep a consistent read-only experience.  
**Consequence:** Try It Out is out of scope, and large/cyclic schemas need explicit limits.

## ADR-004 - Child Process Ownership

**Status:** Accepted  
**Decision:** Stop only processes started and tracked by the current application session.  
**Reason:** Prevent termination of unrelated developer or system processes.  
**Consequence:** The app does not reattach to or kill guessed orphan processes after restart.

## ADR-005 - JSON Configuration

**Status:** Accepted  
**Decision:** Use versioned JSON in the user application-data directory with atomic replacement.  
**Reason:** Human-readable sharing, import/export, simple backup, and no database requirement.  
**Consequence:** Schema migrations and secret exclusion are mandatory.

## ADR-006 - Separate Executable and Arguments

**Status:** Accepted  
**Decision:** Model process commands as executable plus argument array with shell execution disabled.  
**Reason:** Safer validation, quoting, and cross-platform behavior than arbitrary shell strings.  
**Consequence:** Shell pipelines and shell-specific syntax are intentionally unsupported.

## ADR-007 - Session-Only Uptime

**Status:** Accepted for MVP  
**Decision:** Calculate uptime from completed checks in the active application session.  
**Reason:** Provide useful feedback without introducing historical storage outside MVP scope.  
**Consequence:** Uptime resets on restart and environment switch.

## ADR-008 - Windows-First MVP

**Status:** Accepted  
**Decision:** Release and validate Windows x64 first while keeping adapters cross-platform.  
**Reason:** Reduce initial packaging and process-management risk.  
**Consequence:** Other platforms remain planned, not supported, until validated.

## ADR Template

New decisions should include identifier, title, status, context, decision, reason, consequences, and date. Superseded decisions remain in this file and link to their replacement.

