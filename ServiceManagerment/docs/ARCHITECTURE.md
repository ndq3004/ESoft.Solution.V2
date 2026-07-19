# Architecture

## Purpose

This document defines the technical boundaries for E-Soft Health Check Desktop. The application uses Clean Architecture with MVVM and keeps operating-system, network, and file-system details outside the UI layer.

## Solution Structure

| Project | Responsibility |
|---|---|
| `ESoft.HealthCheck.Domain` | Entities, value objects, enums, and domain rules with no external dependencies |
| `ESoft.HealthCheck.Application` | Use cases, ports, validation, orchestration, and DTOs |
| `ESoft.HealthCheck.Infrastructure` | HTTP, JSON configuration, process control, logging, and platform adapters |
| `ESoft.HealthCheck.Desktop` | Avalonia views, view models, navigation, themes, and composition root |
| `ESoft.HealthCheck.Tests` | Unit, integration, and selected UI tests |

## Dependency Rules

- Domain must not depend on another project.
- Application may depend only on Domain.
- Infrastructure may depend on Application and Domain.
- Desktop may depend on Application and Infrastructure only at the composition root.
- Views and ViewModels must not directly access `HttpClient`, the file system, or `System.Diagnostics.Process`.
- Infrastructure models must be mapped to application or domain models before reaching the UI.

## Main Ports

- `IHealthCheckService`
- `ISwaggerDocumentService`
- `IServiceProcessManager`
- `IConfigurationService`
- `IEnvironmentProfileService`
- `INotificationService`
- `IApplicationShutdownService`

## Data Flow

```text
Avalonia View
  -> ViewModel / Command
  -> Application use case
  -> Infrastructure adapter
  -> File, process, or remote HTTP endpoint
  -> Result/DTO
  -> ViewModel state on the UI thread
```

## Dependency Injection

- Register services in the Desktop composition root.
- Use constructor injection; do not use a service locator.
- Register typed or named clients through `IHttpClientFactory`.
- Application and infrastructure services are singleton only when they are explicitly thread-safe and own application-wide state; otherwise use transient services.
- The process registry and active configuration store are application-scoped singletons.

## Navigation

- A shell ViewModel owns the selected navigation item and current content ViewModel.
- Overview, Settings, About, and each service entry are addressable navigation targets.
- Service navigation carries a stable `ServiceId`, never a display name.
- Navigation must not start blocking I/O on the UI thread.

## Background Work and Cancellation

- Application lifetime owns a root `CancellationTokenSource`.
- Manual refresh, automatic refresh, Swagger loading, startup readiness, and shutdown operations accept `CancellationToken`.
- A refresh gate prevents overlapping refresh cycles; a scheduled cycle is skipped when one is already running.
- Per-service health checks run concurrently with a configurable maximum degree of parallelism.
- Expected cancellation is not treated as failure.

## UI Thread Rules

- Network, file, parsing, and process operations execute off the UI thread.
- ViewModel-bound collections and properties are updated through the Avalonia dispatcher when required.
- Prefer building immutable result snapshots off-thread and applying one bounded UI update after an operation completes.

## Core Models

- `EnvironmentProfile`
- `ServiceDefinition`
- `GlobalSettings`
- `HealthCheckResult`
- `DependencyHealthResult`
- `ServiceRuntimeState`
- `TrackedProcess`
- `SwaggerDocumentModel`
- `OperationError`

## Runtime State

Configuration is persisted. Health history, process handles, log buffers, and uptime counters are in-memory for the MVP and are reset when the application exits.

## External Boundaries

- Configuration: versioned JSON in the user application-data directory.
- Health and Swagger: outbound HTTP only.
- Process management: executable plus argument list; shell execution is disabled.
- Logging: structured rolling files in the user application-data directory.

