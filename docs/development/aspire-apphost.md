# Local development with ESoft.AppHost

`ESoft.AppHost` is an optional local orchestration tool. It is not deployed to
production, and no ESoft service depends on it at runtime.

## Prerequisites

- .NET SDK 9, as pinned by `global.json`.
- Docker Desktop running Linux containers for the Full profile.

## Core profile

Core is the default and starts Gateway, Products, and Cart:

```powershell
dotnet run --project ESoft.AppHost
```

The terminal prints the authenticated Aspire Dashboard URL. Open it to inspect
resources, endpoints, traces, metrics, and console logs. AppHost supplies the
dynamic Products endpoint to Cart and the Products/Cart destinations to Gateway.

## Full profile

Full starts all executable services and local SQL Server, RabbitMQ, and Redis:

```powershell
$env:AppHost__Profile = "Full"
dotnet run --project ESoft.AppHost
```

The SQL databases use a persistent Docker volume. RabbitMQ uses local
development credentials from the AppHost configuration and exposes its
management UI through the Aspire Dashboard.

AppHost creates database resources and injects connection strings, but it does
not run EF migrations. Apply reviewed migrations explicitly before expecting
database-backed services to become ready.

## Return to independent startup

Any service can still run without AppHost:

```powershell
dotnet run --project ESoft.Products/ESoft.Products.API
```

Docker Compose remains available as a local infrastructure fallback. AppHost
uses dynamically assigned host ports, so it can avoid fixed-port collisions;
running duplicate dependency stacks is still discouraged because it makes local
diagnostics and data ownership confusing.
