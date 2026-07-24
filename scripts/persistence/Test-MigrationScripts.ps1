$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "../..")
$services = @(
    @{ Project = "ESoft.Orders/ESoft.Orders.Infrastructure/ESoft.Orders.Infrastructure.csproj"; Startup = "ESoft.Orders/ESoft.Orders.API/ESoft.Orders.API.csproj"; Context = "OrdersDbContext" },
    @{ Project = "ESoft.Inventory/ESoft.Inventory.Worker/ESoft.Inventory.Worker.csproj"; Startup = "ESoft.Inventory/ESoft.Inventory.Worker/ESoft.Inventory.Worker.csproj"; Context = "InventoryDbContext" },
    @{ Project = "ESoft.Payments/ESoft.Payments.Service/ESoft.Payments.Service.csproj"; Startup = "ESoft.Payments/ESoft.Payments.Service/ESoft.Payments.Service.csproj"; Context = "PaymentsDbContext" },
    @{ Project = "ESoft.Shippings/ESoft.Shippings.Worker/ESoft.Shippings.Worker.csproj"; Startup = "ESoft.Shippings/ESoft.Shippings.Worker/ESoft.Shippings.Worker.csproj"; Context = "ShippingDbContext" }
)

Push-Location $root
try {
    dotnet tool restore
    foreach ($service in $services) {
        dotnet tool run dotnet-ef migrations script --idempotent --no-build --project $service.Project --startup-project $service.Startup --context $service.Context --output (Join-Path $env:TEMP "$($service.Context).sql")
        if ($LASTEXITCODE -ne 0) { throw "Migration script validation failed for $($service.Context)." }
    }
}
finally {
    Pop-Location
}
