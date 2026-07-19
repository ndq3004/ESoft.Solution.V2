# Step 001 - Foundation

## Environment discovery

- The workstation has .NET SDK 9.0.304; .NET 10 is not installed.
- The application therefore targets `net9.0` so every increment can be compiled locally.
- The projects remain compatible with a future target-framework-only move to .NET 10.
- Existing edits in the microservice projects are unrelated and are not modified.

## Project boundaries

- `ESoft.HealthCheck.Domain`: configuration, health, process, and Swagger models.
- `ESoft.HealthCheck.Application`: interfaces and orchestration.
- `ESoft.HealthCheck.Infrastructure`: JSON, HTTP, OpenAPI, and owned-process adapters.
- `ESoft.HealthCheck.Desktop`: Avalonia UI and application composition.

## Package selection

- Avalonia Desktop and Fluent Theme 12.1.0.
- CommunityToolkit.Mvvm 8.4.2.

## Safety decisions

- Process commands are executable plus argument arrays; shell execution is disabled.
- Only live process handles created and retained by this application may be terminated.
- Configuration is stored in the current user's application-data directory.

