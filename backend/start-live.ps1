# Runs the locally built API (Release) against the LIVE Azure database, for checking a change
# before it is merged. Reads only what you type; nothing is stored.
#
#   .\start-live.ps1                 asks for the Azure connection string
#   $env:LIVE_DB = '...'; .\start-live.ps1
#
# Then open the site build that points at http://localhost:5090.
param(
    [int] $Port = 5090
)

$dll = Join-Path $PSScriptRoot 'src\ECommerceSaaS.Api\bin\Release\net9.0\ECommerceSaaS.Api.dll'
if (-not (Test-Path $dll)) { throw "Build first: dotnet build -c Release (no $dll)" }

$cs = $env:LIVE_DB
if (-not $cs) { $cs = Read-Host 'Azure SQL connection string (portal > dokan-service > Connection strings > Default)' }
if (-not $cs) { throw 'No connection string.' }

$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__Default = $cs
Write-Host "API on http://localhost:$Port against the live database (first call may take ~60s while Azure SQL wakes up)."
Push-Location (Split-Path $dll)
try { dotnet $dll --urls "http://0.0.0.0:$Port" }
finally { Pop-Location }
