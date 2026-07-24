# .NET version: 8.0
# API to start: ESoft.CRM.API
# Assignment link: https://esofttech.atlassian.net/wiki/external/YjRlMjg1MmUyMTQ4NDMyM2E5ZDkyNjRlNDBlM2JhOTc

## Order Saga Demo

This solution includes a MassTransit + RabbitMQ saga flow across:

- `ESoft.Orders.API`
- `ESoft.Orders.Application`
- `ESoft.Orders.Domain`
- `ESoft.Orders.Infrastructure`
- `ESoft.Inventory.Worker`
- `ESoft.Payments.Service`
- `ESoft.Shippings.Worker`
- shared message contracts in `ESoft.Contracts`

RabbitMQ is the bus transport. Redis stores `OrderState` saga instances for the Orders orchestrator.
`ESoft.Orders.API` is the composition root, `ESoft.Orders.Application` owns the MediatR use cases and transport-independent publisher port, `ESoft.Orders.Domain` owns the order aggregate and repository contract, and `ESoft.Orders.Infrastructure` owns the saga, repository, integration-message mappings, and MassTransit adapters.

Flow:

`OrderSubmitted -> ReserveInventory -> ChargePayment -> ShipOrder -> SendOrderNotification`

Compensation on shipping failure:

`ShipmentFailed -> RefundPayment -> ReleaseInventory -> CancelOrder`

Integration messages are grouped by bounded context under `ESoft.Contracts`; the major version appears in the folder and CLR namespace, while message class/file names retain clean business names. The P1 migration replaced the original unversioned local/demo message identities atomically. Drain or purge queues containing the old CLR message types and clear unfinished saga keys using the configured Redis key prefix before running the updated services against existing RabbitMQ/Redis instances.

Run RabbitMQ and Redis locally:

```powershell
docker compose -f docker-compose.saga.yml up -d
```

Run the four services in separate terminals:

```powershell
dotnet run --project ESoft.Orders\ESoft.Orders.API\ESoft.Orders.API.csproj
dotnet run --project ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj
dotnet run --project ESoft.Payments\ESoft.Payments.Service\ESoft.Payments.Service.csproj
dotnet run --project ESoft.Shippings\ESoft.Shippings.Worker\ESoft.Shippings.Worker.csproj
```

Post to `POST /api/orders`. Use a `shipToAddress` containing `fail` to trigger the shipment-failure compensation path.

## E-Commerce Services

The solution also contains five independently deployable service foundations. Each service is split into Domain, Application, Infrastructure, and API assemblies:

- `ESoft.Cart`: customer-cart operations with an in-memory repository.
- `ESoft.Identity`: account registration and PBKDF2 credential verification.
- `ESoft.Promotions`: promotion creation and discount evaluation.
- `ESoft.Notifications`: channel-neutral notification delivery and status tracking.
- `ESoft.Search`: product indexing, keyword search, filtering, and sorting.

The infrastructure implementations are intentionally in-memory for local development and can be replaced behind their domain interfaces. Each API can be started with `dotnet run --project <path-to-api-csproj>`.

## API discovery and health monitoring

Every backend API exposes the same discovery endpoints in all environments:

- `GET /health` returns `Healthy` with HTTP 200 when the API process is available.
- `GET /swagger/v1/swagger.json` returns the OpenAPI document for machine-readable endpoint discovery.
- `GET /swagger` opens the interactive Swagger UI.

These conventions apply to Cart, CRM, Identity, Notifications, Orders, Products, Promotions, Search, and SignalR APIs. Worker projects do not host HTTP endpoints and are not included. Configure a unique base URL for each API when running several services together; a monitoring application can combine that base URL with the paths above.

The browser entry point is `ESoft.Gateway` at `http://localhost:5100`. It routes the versioned `/api/v1` contracts and owns the development CORS policy. Configure the web app with `VITE_API_BASE_URL=http://localhost:5100/api/v1`; backend services remain independently addressable for service-to-service traffic and diagnostics.

## P2 persistence

Orders, Inventory, Payments and Shipping use service-owned SQL Server databases and EF Core migrations. Copy `.env.persistence.example` into your local secret/environment setup, set a non-committed SQL password, and start local SQL Server with `docker compose -f docker-compose.persistence.yml up -d`. Applications do not run production migrations automatically.

Restore the pinned local EF tool with `dotnet tool restore`. Migration bundles and validation scripts are under `scripts/persistence`; operational guidance is under `docs/operations`. Each service owns its own `DbContext`, migrations and connection string.
