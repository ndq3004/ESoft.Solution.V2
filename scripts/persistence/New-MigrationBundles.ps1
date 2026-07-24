param(
    [Parameter(Mandatory = $true)]
    [string]$Runtime,
    [string]$OutputDirectory = "artifacts/migrations"
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "../..")
$output = Join-Path $root $OutputDirectory
New-Item -ItemType Directory -Force -Path $output | Out-Null

$services = @(
    @{ Name = "orders"; Project = "ESoft.Orders/ESoft.Orders.Infrastructure/ESoft.Orders.Infrastructure.csproj"; Startup = "ESoft.Orders/ESoft.Orders.API/ESoft.Orders.API.csproj"; Context = "OrdersDbContext" },
    @{ Name = "inventory"; Project = "ESoft.Inventory/ESoft.Inventory.Worker/ESoft.Inventory.Worker.csproj"; Startup = "ESoft.Inventory/ESoft.Inventory.Worker/ESoft.Inventory.Worker.csproj"; Context = "InventoryDbContext" },
    @{ Name = "payments"; Project = "ESoft.Payments/ESoft.Payments.Service/ESoft.Payments.Service.csproj"; Startup = "ESoft.Payments/ESoft.Payments.Service/ESoft.Payments.Service.csproj"; Context = "PaymentsDbContext" },
    @{ Name = "shipping"; Project = "ESoft.Shippings/ESoft.Shippings.Worker/ESoft.Shippings.Worker.csproj"; Startup = "ESoft.Shippings/ESoft.Shippings.Worker/ESoft.Shippings.Worker.csproj"; Context = "ShippingDbContext" }
)

Push-Location $root
try {
    dotnet tool restore
    foreach ($service in $services) {
        $target = Join-Path $output "$($service.Name)-migrate"
        dotnet tool run dotnet-ef migrations bundle --force --self-contained --runtime $Runtime --project $service.Project --startup-project $service.Startup --context $service.Context --output $target
        if ($LASTEXITCODE -ne 0) { throw "Failed to build migration bundle for $($service.Name)." }
    }
}
finally {
    Pop-Location
}
