[CmdletBinding()]
param(
    [ValidateSet('smoke', 'load', 'stress', 'soak')]
    [string]$Scenario = 'smoke',
    [Parameter(Mandatory)]
    [string]$BaseUrl,
    [string]$ProductId = '6e19c91b-b5d6-4940-a3b9-a3bd25d370c1',
    [string]$VariantId = '16b7cb66-7c82-4e0d-aeb4-a1b26a968901'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$runId = Get-Date -Format 'yyyyMMdd-HHmmss'
$artifactDirectory = Join-Path $root "artifacts\order-stress\$runId"
New-Item -ItemType Directory -Path $artifactDirectory -Force | Out-Null

if (-not (Get-Command k6 -ErrorAction SilentlyContinue)) {
    throw 'k6 is required. Install it, then run this command again.'
}

$script = Join-Path $root "tests\load\order\order-$Scenario.js"
& k6 run --summary-export (Join-Path $artifactDirectory 'summary.json') `
    -e "BASE_URL=$BaseUrl" -e "PRODUCT_ID=$ProductId" -e "VARIANT_ID=$VariantId" $script
if ($LASTEXITCODE -ne 0) { throw "k6 $Scenario scenario failed." }

Write-Host "Artifacts: $artifactDirectory"
