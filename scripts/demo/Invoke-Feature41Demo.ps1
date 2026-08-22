[CmdletBinding()]
param(
    [string]$SqlServer = ".\SQLEXPRESS",
    [switch]$KeepServicesRunning
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
Set-Location $repoRoot

$runId = Get-Date -Format "yyyyMMdd-HHmmss"
$databaseSuffix = $runId.Replace("-", "")
$productsDatabase = "ESoft_Products_Feature41_$databaseSuffix"
$ordersDatabase = "ESoft_Orders_Feature41_$databaseSuffix"
$inventoryDatabase = "ESoft_Inventory_Feature41_$databaseSuffix"
$paymentsDatabase = "ESoft_Payments_Feature41_$databaseSuffix"
$shippingDatabase = "ESoft_Shipping_Feature41_$databaseSuffix"
$rabbitVirtualHost = "feature41_$databaseSuffix"

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:DOTNET_ENVIRONMENT = "Development"
$env:ConnectionStrings__Products = "Server=$SqlServer;Database=$productsDatabase;Integrated Security=True;TrustServerCertificate=True"
$env:ConnectionStrings__Orders = "Server=$SqlServer;Database=$ordersDatabase;Integrated Security=True;TrustServerCertificate=True"
$env:ConnectionStrings__Inventory = "Server=$SqlServer;Database=$inventoryDatabase;Integrated Security=True;TrustServerCertificate=True"
$env:ConnectionStrings__Payments = "Server=$SqlServer;Database=$paymentsDatabase;Integrated Security=True;TrustServerCertificate=True"
$env:ConnectionStrings__Shipping = "Server=$SqlServer;Database=$shippingDatabase;Integrated Security=True;TrustServerCertificate=True"
$env:Services__Products = "http://localhost:5204/"
$env:RabbitMq__VirtualHost = $rabbitVirtualHost

$artifactDirectory = Join-Path $repoRoot "artifacts\feature41-demo\$runId"
New-Item -ItemType Directory -Force -Path $artifactDirectory | Out-Null
$processes = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()

function Invoke-DotNetEfUpdate {
    param([string]$Project, [string]$StartupProject, [string]$Context)
    & dotnet ef database update --project $Project --startup-project $StartupProject --context $Context
    if ($LASTEXITCODE -ne 0) { throw "Migration failed for $Context." }
}

function Start-DemoService {
    param([string]$Name, [string[]]$Arguments)
    $stdout = Join-Path $artifactDirectory "$Name.stdout.log"
    $stderr = Join-Path $artifactDirectory "$Name.stderr.log"
    $process = Start-Process dotnet -ArgumentList $Arguments -PassThru -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    $processes.Add($process)
}

function Wait-Healthy {
    param([string]$Uri, [int]$TimeoutSeconds = 90)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        try {
            $response = Invoke-WebRequest -UseBasicParsing -Uri $Uri -TimeoutSec 3
            if ($response.StatusCode -eq 200) { return }
        } catch {
            Start-Sleep -Seconds 2
        }
    } while ((Get-Date) -lt $deadline)
    throw "Service did not become healthy: $Uri"
}

function Invoke-SqlScalar {
    param([string]$Database, [string]$Query)
    $output = & sqlcmd -S $SqlServer -E -h -1 -W -d $Database -Q $Query
    if ($LASTEXITCODE -ne 0) { throw "SQL query failed for $Database." }
    $value = $output | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -First 1
    if ($null -eq $value) { return "" }
    return $value.Trim()
}

function Wait-WorkflowState {
    param([Guid]$OrderId, [string]$ExpectedState, [int]$TimeoutSeconds = 90)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $state = Invoke-SqlScalar $ordersDatabase "SET NOCOUNT ON; SELECT CurrentState FROM dbo.OrderWorkflows WHERE CorrelationId = '$OrderId';"
        if ($state -eq $ExpectedState) { return }
        Start-Sleep -Seconds 2
    } while ((Get-Date) -lt $deadline)
    throw "Order $OrderId did not reach $ExpectedState. Last state: $state"
}

try {
    & docker compose -f docker-compose.saga.yml up -d
    if ($LASTEXITCODE -ne 0) { throw "Failed to start RabbitMQ and Redis." }

    $rabbitDeadline = (Get-Date).AddMinutes(2)
    $rabbitCredentials = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes("guest:guest"))
    $rabbitHeaders = @{ Authorization = "Basic $rabbitCredentials" }
    do {
        try {
            Invoke-RestMethod -Uri "http://localhost:15672/api/overview" -Headers $rabbitHeaders | Out-Null
            break
        } catch { Start-Sleep -Seconds 2 }
    } while ((Get-Date) -lt $rabbitDeadline)
    if ((Get-Date) -ge $rabbitDeadline) { throw "RabbitMQ management API did not become ready." }
    Invoke-RestMethod -Method Put -Uri "http://localhost:15672/api/vhosts/$rabbitVirtualHost" -Headers $rabbitHeaders -ContentType "application/json" -Body "{}" | Out-Null
    $permissionBody = '{"configure":".*","write":".*","read":".*"}'
    Invoke-RestMethod -Method Put -Uri "http://localhost:15672/api/permissions/$rabbitVirtualHost/guest" -Headers $rabbitHeaders -ContentType "application/json" -Body $permissionBody | Out-Null

    & sqlcmd -S $SqlServer -E -h -1 -W -Q "SET NOCOUNT ON; SELECT @@SERVERNAME;"
    if ($LASTEXITCODE -ne 0) { throw "Cannot connect to local SQL Server '$SqlServer' with Windows authentication." }

    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw "dotnet tool restore failed." }
    Invoke-DotNetEfUpdate "ESoft.Products\ESoft.Products.Infrastructure\ESoft.Products.Infrastructure.csproj" "ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj" "ProductsDbContext"
    Invoke-DotNetEfUpdate "ESoft.Orders\ESoft.Orders.Infrastructure\ESoft.Orders.Infrastructure.csproj" "ESoft.Orders\ESoft.Orders.API\ESoft.Orders.API.csproj" "OrdersDbContext"
    Invoke-DotNetEfUpdate "ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj" "ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj" "InventoryDbContext"
    Invoke-DotNetEfUpdate "ESoft.Payments\ESoft.Payments.Service\ESoft.Payments.Service.csproj" "ESoft.Payments\ESoft.Payments.Service\ESoft.Payments.Service.csproj" "PaymentsDbContext"
    Invoke-DotNetEfUpdate "ESoft.Shippings\ESoft.Shippings.Worker\ESoft.Shippings.Worker.csproj" "ESoft.Shippings\ESoft.Shippings.Worker\ESoft.Shippings.Worker.csproj" "ShippingDbContext"

    Start-DemoService "products" @("run", "--project", "ESoft.Products\ESoft.Products.API\ESoft.Products.API.csproj", "--launch-profile", "http", "--", "--CatalogSeed:Enabled=true")
    Wait-Healthy "http://localhost:5204/health"
    Start-DemoService "orders" @("run", "--project", "ESoft.Orders\ESoft.Orders.API\ESoft.Orders.API.csproj", "--launch-profile", "http")
    Start-DemoService "inventory" @("run", "--project", "ESoft.Inventory\ESoft.Inventory.Worker\ESoft.Inventory.Worker.csproj")
    Start-DemoService "payments" @("run", "--project", "ESoft.Payments\ESoft.Payments.Service\ESoft.Payments.Service.csproj")
    Start-DemoService "shipping" @("run", "--project", "ESoft.Shippings\ESoft.Shippings.Worker\ESoft.Shippings.Worker.csproj")
    Wait-Healthy "http://localhost:5057/health"
    Start-Sleep -Seconds 8

    $line = @{ productId = "6e19c91b-b5d6-4940-a3b9-a3bd25d370c1"; variantId = "16b7cb66-7c82-4e0d-aeb4-a1b26a968901"; quantity = 1 }
    $successHeaders = @{ "X-Cart-Session" = "feature41-automated"; "Idempotency-Key" = [Guid]::NewGuid().ToString() }
    $successBody = @{ shipToAddress = "1 Success Street"; lines = @($line) } | ConvertTo-Json -Depth 4
    $success = Invoke-RestMethod -Method Post -Uri "http://localhost:5057/api/v1/demo-checkout" -Headers $successHeaders -ContentType "application/json" -Body $successBody
    Wait-WorkflowState $success.orderId "Completed"

    $replayed = Invoke-RestMethod -Method Post -Uri "http://localhost:5057/api/v1/demo-checkout" -Headers $successHeaders -ContentType "application/json" -Body $successBody
    if ($replayed.orderId -ne $success.orderId) { throw "Idempotent replay returned a different Order ID." }
    $successOrderCount = Invoke-SqlScalar $ordersDatabase "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.Orders WHERE Id = '$($success.orderId)';"
    if ($successOrderCount -ne "1") { throw "Idempotent replay created duplicate Orders." }

    $failureHeaders = @{ "X-Cart-Session" = "feature41-automated"; "Idempotency-Key" = [Guid]::NewGuid().ToString() }
    $failureBody = @{ shipToAddress = "1 DEMO-SHIPPING-FAIL Street"; lines = @($line) } | ConvertTo-Json -Depth 4
    $failed = Invoke-RestMethod -Method Post -Uri "http://localhost:5057/api/v1/demo-checkout" -Headers $failureHeaders -ContentType "application/json" -Body $failureBody
    Wait-WorkflowState $failed.orderId "Compensated"
    $reservationState = Invoke-SqlScalar $inventoryDatabase "SET NOCOUNT ON; SELECT Status FROM dbo.InventoryReservations WHERE OrderId = '$($failed.orderId)';"
    $refundCount = Invoke-SqlScalar $paymentsDatabase "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.Refunds r JOIN dbo.Payments p ON p.Id = r.PaymentId WHERE p.OrderId = '$($failed.orderId)';"
    if ($reservationState -ne "Released" -or $refundCount -ne "1") { throw "Compensation evidence is incomplete." }

    $result = [ordered]@{
        RunId = $runId
        SuccessOrderId = $success.orderId
        SuccessState = "Completed"
        IdempotentReplayOrderId = $replayed.orderId
        CompensatedOrderId = $failed.orderId
        CompensationState = "Compensated"
        ReservationState = $reservationState
        RefundCount = [int]$refundCount
        Databases = @($productsDatabase, $ordersDatabase, $inventoryDatabase, $paymentsDatabase, $shippingDatabase)
        RabbitVirtualHost = $rabbitVirtualHost
        ArtifactDirectory = $artifactDirectory
    }
    $result | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $artifactDirectory "result.json")
    $result
}
finally {
    if (-not $KeepServicesRunning) {
        foreach ($process in $processes) {
            if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
        }
    }
}
