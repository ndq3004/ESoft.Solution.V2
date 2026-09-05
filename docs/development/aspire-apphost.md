# Local development with ESoft.AppHost

`ESoft.AppHost` is an optional local orchestration tool. It is not deployed to
production, and no ESoft service depends on it at runtime.

## Prerequisites

- .NET SDK 9, as pinned by `global.json`.
- Docker Desktop running Linux containers for the Full profile.

## Core profile

Core starts Gateway, Products, and Cart. Select it explicitly in a Debug build:

```powershell
$env:AppHost__Profile = "Core"
dotnet run --project ESoft.AppHost
```

The terminal prints the authenticated Aspire Dashboard URL. Open it to inspect
resources, endpoints, traces, metrics, and console logs. AppHost supplies the
dynamic Products endpoint to Cart and the Products/Cart destinations to Gateway.

## Full profile

Full starts all executable services and local SQL Server, RabbitMQ, and Redis. It is the Debug-build default, with local RabbitMQ `guest` credentials supplied automatically:

```powershell
dotnet run --project ESoft.AppHost
```

Explicit configuration overrides these Debug defaults. Release builds require the profile and RabbitMQ credentials to be configured through environment variables, user-secrets, or the deployment secret store.

The SQL databases use a persistent Docker volume. RabbitMQ uses local
development credentials from the AppHost configuration and exposes its
management UI through the Aspire Dashboard.

AppHost creates database resources and injects connection strings, but it does
not run EF migrations. Apply reviewed migrations explicitly before expecting
database-backed services to become ready.

## Database mode

`AppHost:DatabaseMode` applies to every AppHost profile and accepts:

- `Managed` (default): AppHost creates and manages the SQL Server container.
- `Local`: AppHost uses one base connection string for SQL Server running on
  the development machine and does not create the SQL Server container.

For local SQL Server, keep the base connection string outside source control:

```powershell
dotnet user-secrets set "AppHost:DatabaseMode" "Local" --project ESoft.AppHost
dotnet user-secrets set "ConnectionStrings:LocalSqlServer" "Server=.\SQLEXPRESS;Integrated Security=True;TrustServerCertificate=True" --project ESoft.AppHost
dotnet run --project ESoft.AppHost
```

The base connection string must not select a database. AppHost appends the
service-owned database names `ESoft_Products`, `ESoft_Orders`,
`ESoft_Promotions`, `ESoft_Payments`, `ESoft_Inventory`, and `ESoft_Shipping`
as required by the selected profile. AppHost does not start, stop, create, or
migrate databases on the local SQL Server.

## OrderStress profile

OrderStress starts only the Order critical path: Gateway, Products, Orders,
Inventory, Payments, Shipping, SQL Server, and RabbitMQ. It excludes Cart,
Redis, the legacy Payments worker, and unrelated APIs so their resource usage
does not distort Order load-test results.

Select the dedicated launch profile:

```powershell
dotnet run --project ESoft.AppHost --launch-profile order-stress
```

AppHost creates the five service-owned database resources but does not apply
their EF Core migrations. Apply the Products, Orders, Inventory, Payments, and
Shipping migrations before starting the load test.

## Return to independent startup

Any service can still run without AppHost:

```powershell
dotnet run --project ESoft.Products/ESoft.Products.API
```

Docker Compose remains available as a local infrastructure fallback. AppHost
uses dynamically assigned host ports, so it can avoid fixed-port collisions;
running duplicate dependency stacks is still discouraged because it makes local
diagnostics and data ownership confusing.

## Shared local authentication

When services run through AppHost, configure authentication once in
`ESoft.AppHost/appsettings.json` under `AppHost:SharedSecurity`:

```json
{
  "AppHost": {
    "SharedSecurity": {
      "Authentication": {
        "Authority": "https://login.microsoftonline.com/<tenant-id>/v2.0",
        "Issuer": "https://login.microsoftonline.com/<tenant-id>/v2.0",
        "Audience": "api://<api-client-id>",
        "RequireHttpsMetadata": true,
        "ClockSkewSeconds": 60
      },
      "Authorization": {
        "Mode": "Local",
        "PolicyVersion": "p3.1-local-v1",
        "CacheDurationSeconds": 0
      }
    }
  }
}
```

AppHost supplies these values to Gateway and every API as environment
variables. A service-specific value can override a shared value:

```json
{
  "AppHost": {
    "Services": {
      "Orders": {
        "Authentication": {
          "Audience": "api://esoft-orders"
        }
      }
    }
  }
}
```

The override order is `AppHost:Services:<Service>` first, then
`AppHost:SharedSecurity`. AppHost environment values take precedence over each
service's `appsettings.json`. When a service runs independently, its normal
configuration providers remain unchanged.
