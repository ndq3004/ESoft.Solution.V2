# Feature 4.1 local workflow demonstration

This runbook proves one successful order and one shipping-failure compensation using SQL Server, RabbitMQ, the real service consumers, and the Orders Saga. Run all commands from the repository root in PowerShell. Keep secrets outside source control.

For an automated run of all steps below, use `scripts/demo/Invoke-Feature41Demo.ps1`. It defaults to the local `.\SQLEXPRESS` instance with Windows authentication, creates fresh timestamped Feature 4.1 databases and a dedicated RabbitMQ virtual host without altering existing service data, writes service logs and `result.json` under `artifacts/feature41-demo`, and stops only the service processes it starts.

```powershell
.\scripts\demo\Invoke-Feature41Demo.ps1
```

Supply `-SqlServer` when SSMS connects to a different local instance.

## 1. Start infrastructure

```powershell
$env:ESoft_SQL_SA_PASSWORD = Read-Host "Local SQL sa password"
docker compose -f docker-compose.persistence.yml up -d
docker compose -f docker-compose.saga.yml up -d
docker compose -f docker-compose.persistence.yml ps
docker compose -f docker-compose.saga.yml ps
```

Wait until SQL Server is healthy and RabbitMQ is running. RabbitMQ management is available at `http://localhost:15672` with the local `guest` account.
Workflow deadlines are persisted in Orders and enforced by the reconciliation worker; broker-delayed scheduling is not required for correctness.

## 2. Configure service-owned databases

Use the same local password entered above without writing it to a tracked file:

```powershell
$sqlPassword = $env:ESoft_SQL_SA_PASSWORD
$env:ConnectionStrings__Products = "Server=localhost,1433;Database=ESoft_Products;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:ConnectionStrings__Orders = "Server=localhost,1433;Database=ESoft_Orders;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:ConnectionStrings__Inventory = "Server=localhost,1433;Database=ESoft_Inventory;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:ConnectionStrings__Payments = "Server=localhost,1433;Database=ESoft_Payments;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:ConnectionStrings__Shipping = "Server=localhost,1433;Database=ESoft_Shipping;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:Services__Products = "http://localhost:5204/"
```

Apply every service-owned migration. Applications do not migrate databases automatically.

```powershell
dotnet tool restore
dotnet ef database update --project ESoft.Products\ESoft.Products.Infrastructure\ESoft.Products.Infrastructure.csproj --startup-project ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj --context ProductsDbContext
dotnet ef database update --project ESoft.Orders\ESoft.Orders.Infrastructure\ESoft.Orders.Infrastructure.csproj --startup-project ESoft.Orders\ESoft.Orders.API\ESoft.Orders.API.csproj --context OrdersDbContext
dotnet ef database update --project ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj --startup-project ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj --context InventoryDbContext
dotnet ef database update --project ESoft.Payments\ESoft.Payments.Service\ESoft.Payments.Service.csproj --startup-project ESoft.Payments\ESoft.Payments.Service\ESoft.Payments.Service.csproj --context PaymentsDbContext
dotnet ef database update --project ESoft.Shippings\ESoft.Shippings.Worker\ESoft.Shippings.Worker.csproj --startup-project ESoft.Shippings\ESoft.Shippings.Worker\ESoft.Shippings.Worker.csproj --context ShippingDbContext
```

## 3. Start the workflow services

Open five PowerShell terminals. Set the matching connection string from step 2 in each terminal, plus the shared RabbitMQ defaults. Start Products once with its idempotent development seed enabled:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj --launch-profile http -- --CatalogSeed:Enabled=true
```

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Services__Products = "http://localhost:5204/"
dotnet run --project ESoft.Orders\ESoft.Orders.API\ESoft.Orders.API.csproj --launch-profile http
```

```powershell
$env:DOTNET_ENVIRONMENT = "Development"
dotnet run --project ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj
```

```powershell
$env:DOTNET_ENVIRONMENT = "Development"
dotnet run --project ESoft.Payments\ESoft.Payments.Service\ESoft.Payments.Service.csproj
```

```powershell
$env:DOTNET_ENVIRONMENT = "Development"
dotnet run --project ESoft.Shippings\ESoft.Shippings.Worker\ESoft.Shippings.Worker.csproj
```

Confirm `http://localhost:5204/health` and `http://localhost:5057/health` return healthy responses.

## 4. Demonstrate the success path

The seeded Air Knit Runner and its Inventory stock share the identifiers below. Use a new idempotency key for a new demonstration run.

```powershell
$successKey = [guid]::NewGuid().ToString()
$headers = @{ "X-Cart-Session" = "feature41-demo"; "Idempotency-Key" = $successKey }
$body = @{
  shipToAddress = "1 Success Street"
  lines = @(@{
    productId = "6e19c91b-b5d6-4940-a3b9-a3bd25d370c1"
    variantId = "16b7cb66-7c82-4e0d-aeb4-a1b26a968901"
    quantity = 1
  })
} | ConvertTo-Json -Depth 4
$success = Invoke-RestMethod -Method Post -Uri "http://localhost:5057/api/v1/demo-checkout" -Headers $headers -ContentType "application/json" -Body $body
$success
```

Expected result: HTTP `202`, followed by `ReserveInventory`, `ChargePayment`, `ShipOrder`, and `SendOrderNotification`. The `OrderWorkflows` row for `$success.orderId` reaches `Completed`; Inventory contains one reserved reservation, Payments contains one payment, and Shipping contains one shipment.

Repeat the same request with the same headers and body. It must return the original Order ID and must not add another Order, reservation, payment, or shipment.

## 5. Demonstrate shipping compensation

The configured carrier adapter rejects an address containing `DEMO-SHIPPING-FAIL`.

```powershell
$failureHeaders = @{ "X-Cart-Session" = "feature41-demo"; "Idempotency-Key" = [guid]::NewGuid().ToString() }
$failureBody = @{
  shipToAddress = "1 DEMO-SHIPPING-FAIL Street"
  lines = @(@{
    productId = "6e19c91b-b5d6-4940-a3b9-a3bd25d370c1"
    variantId = "16b7cb66-7c82-4e0d-aeb4-a1b26a968901"
    quantity = 1
  })
} | ConvertTo-Json -Depth 4
$failed = Invoke-RestMethod -Method Post -Uri "http://localhost:5057/api/v1/demo-checkout" -Headers $failureHeaders -ContentType "application/json" -Body $failureBody
$failed
```

Expected result: payment succeeds, shipment creation fails, then the Saga publishes `RefundPayment`, `ReleaseInventory`, and `CancelOrder`. The `OrderWorkflows` row reaches `Compensated`, its `FailureReason` contains the configured carrier failure, Payments contains a refund, and the matching Inventory reservation is `Released`.

## 6. Verification queries

Run these read-only queries in a SQL client, replacing `<order-id>` with the returned Order ID:

```sql
SELECT Id, Status, TotalAmount FROM ESoft_Orders.dbo.Orders WHERE Id = '<order-id>';
SELECT CorrelationId, CurrentState, PaymentId, ShipmentId, FailureReason, LastCommandMessageId
FROM ESoft_Orders.dbo.OrderWorkflows WHERE CorrelationId = '<order-id>';
SELECT OrderId, Status FROM ESoft_Inventory.dbo.InventoryReservations WHERE OrderId = '<order-id>';
SELECT OrderId, Status, Amount, Currency FROM ESoft_Payments.dbo.Payments WHERE OrderId = '<order-id>';
SELECT p.OrderId, r.Amount, r.Status
FROM ESoft_Payments.dbo.Refunds r
JOIN ESoft_Payments.dbo.Payments p ON p.Id = r.PaymentId
WHERE p.OrderId = '<order-id>';
SELECT OrderId, Status, TrackingReference FROM ESoft_Shipping.dbo.Shipments WHERE OrderId = '<order-id>';
```

Also confirm each service's `InboxState` has one consumer receipt per delivered command and that `OutboxMessage` has no continuously accumulating undelivered rows. Use the Order ID as the correlation identifier in service logs and RabbitMQ diagnostics.

## Automated preflight

Before the provisioned demonstration, run:

```powershell
dotnet test tests\ESoft.P4.Tests\ESoft.P4.Tests.csproj --no-restore
```

The suite covers stable message identity, success to `Completed`, shipping failure through refund/release/cancel to `Compensated`, deterministic adapters, timeouts, recovery, and reliable persistence models.
