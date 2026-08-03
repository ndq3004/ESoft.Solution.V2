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

## Product catalog management

`ESoft.Products` is the authority for Products, Brands, Categories, Product and Variant image metadata, option definitions, immutable globally unique SKUs, Product lifecycle, and effective-dated base prices. It owns the `ProductsDbContext` schema and is the only service allowed to read or write those tables.

Public clients should use:

- `GET /api/v2/products` for the paged, filterable Variant-aware catalog.
- `GET /api/v2/products/{productId}` for Product detail, options, galleries, nullable current prices, and Inventory-projected availability.
- `GET /api/v2/products/{productId}/variants/{variantId}/quote` for the authoritative Products base-price version at a requested UTC time.

The `/api/v1/products` routes are deprecated default-Variant compatibility views. They send `Deprecation: true` and a successor `Link` header. V1 cannot represent a missing current default-Variant price, so it fails closed: such Products are omitted from a returned list page, and detail or quote returns `404`. New integrations must use V2.

Administrative routes are under `/api/v1/admin/catalog` and require an authenticated token satisfying `CatalogManage` (normally the `Administrator` role). Mutations require `If-Match` with the current Product version; Product creation also requires `Idempotency-Key`. Configure the normal shared `Authentication` and `Authorization` sections or the corresponding environment variables. Do not add local admin passwords or bearer tokens to source-controlled settings.

### Run Products independently

Products does not require AppHost to start. The checked-in development default uses Windows LocalDB with integrated authentication, local RabbitMQ on port 5672, a five-minute availability maximum age, and seeding disabled. Override every production database or broker credential through environment variables, user-secrets, or the deployment secret store.

Restore the repository-local EF tool and apply the Products migrations before starting the API; the application never migrates a database automatically:

```powershell
dotnet tool restore
$env:ConnectionStrings__Products = "Server=(localdb)\MSSQLLocalDB;Database=ESoft_Products;Integrated Security=True;TrustServerCertificate=True"
dotnet ef database update --project ESoft.Products\ESoft.Products.Infrastructure\ESoft.Products.Infrastructure.csproj --startup-project ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj --context ProductsDbContext
dotnet run --project ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj
```

For a local RabbitMQ account other than the non-secret development `guest` account, set `RabbitMq__Host`, `RabbitMq__Port`, `RabbitMq__Username`, and `RabbitMq__Password` outside source control. Set `CatalogAvailability__MaximumAge` to a duration from `00:01:00` through `01:00:00`; missing, future, or older availability is `Unknown` and not sellable.

The sample catalog is development-only and explicitly opt-in. Apply migrations first, then run:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj -- --CatalogSeed:Enabled=true
```

The seed is idempotent. Leave `CatalogSeed:Enabled` false for normal startup and every production deployment.

### AppHost and local secrets

The AppHost `Core` profile starts the Products database and RabbitMQ required by Products; `Full` additionally connects Inventory and Search to the same broker. RabbitMQ parameters are marked secret and have no checked-in values. Configure them in the AppHost user-secret store:

```powershell
dotnet user-secrets set "Parameters:rabbitmq-user" "guest" --project ESoft.AppHost\ESoft.AppHost.csproj
dotnet user-secrets set "Parameters:rabbitmq-password" "guest" --project ESoft.AppHost\ESoft.AppHost.csproj
dotnet run --project ESoft.AppHost\ESoft.AppHost.csproj
```

For the compose-managed SQL Server instead of LocalDB, copy `.env.persistence.example` to your non-committed environment setup, replace the placeholder password, start `docker-compose.persistence.yml`, and export `ConnectionStrings__Products` before migration or standalone startup.

### Inventory availability and Search projection ownership

Inventory alone owns on-hand, reserved, and available-to-sell quantities. After a successful reserve or release transaction, Inventory emits versioned `VariantAvailabilityChanged` events. Products consumes only that event into its availability projection; it never updates Inventory quantities. Checkout must still revalidate stock with Inventory even when the public catalog says `InStock`.

Apply Inventory migrations with its own connection string and context:

```powershell
$env:ConnectionStrings__Inventory = "Server=(localdb)\MSSQLLocalDB;Database=ESoft_Inventory;Integrated Security=True;TrustServerCertificate=True"
dotnet ef database update --project ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj --startup-project ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj --context InventoryDbContext
```

Search consumes versioned `ProductPublished`, `ProductChanged`, `ProductUnpublished`, and `ProductArchived` contracts. It does not read Products tables and is not a catalog authority. The current Search index and removal-version tombstones are in memory, so a Search restart requires replaying/rebuilding from the latest ordered Product event stream. During rebuild, apply only a strictly higher version for upserts and an equal-or-higher version for removals; do not reconstruct the index by querying the Products database.

All other services follow the same boundary: call the Products public/service API or consume the stable contracts in `ESoft.Contracts`; never reference `ProductsDbContext`, share its connection string, or query its tables directly.

The offline Feature 1 suite verifies event mapping, atomic EF outbox writes, duplicate/out-of-order consumers, endpoint retry/outbox behavior, and the full HTTP-to-Inventory-to-Search workflow with SQLite and an in-memory transport. It does not prove an external RabbitMQ reconnect/failover or SQL Server broker-delivery cycle; run the same workflow against provisioned SQL Server and RabbitMQ before production rollout.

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
