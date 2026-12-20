[CmdletBinding()]
param(
    [string] $Server   = '(localdb)\MSSQLLocalDB',
    [string] $Database = 'ECommerceSaaS'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot  = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$infraProj = Join-Path $repoRoot 'backend\src\ECommerceSaaS.Infrastructure\ECommerceSaaS.Infrastructure.csproj'

if (-not (Test-Path $infraProj)) { throw "Infrastructure project not found at $infraProj" }

$connection = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True"

Write-Host ""
Write-Host "Scaffolding $Database -> Infrastructure/Generated" -ForegroundColor Cyan
Write-Host ""

dotnet ef dbcontext scaffold $connection Microsoft.EntityFrameworkCore.SqlServer `
    --project    $infraProj `
    --output-dir     Generated `
    --context        AppDbContext `
    --no-onconfiguring `
    --force

if ($LASTEXITCODE -ne 0) { throw "Scaffold failed (dotnet ef exit $LASTEXITCODE)." }

Write-Host ""
Write-Host "Done. Generated files are overwritten - do not hand-edit them." -ForegroundColor Green
Write-Host ""
