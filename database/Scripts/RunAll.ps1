[CmdletBinding()]
param(
    [string] $Server   = '(localdb)\MSSQLLocalDB',
    [string] $Database = 'ECommerceSaaS',
    [switch] $IncludeDemoData,
    [switch] $Recreate,
    # SQL authentication (Azure SQL). When given, the database must already exist:
    # Azure creates it in the portal, and CREATE DATABASE / ALTER DATABASE are not ours to run.
    [string] $User,
    [string] $Password
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot

$sqlcmd = (Get-Command sqlcmd -ErrorAction SilentlyContinue)
if ($null -ne $sqlcmd) {
    $sqlcmdPath = $sqlcmd.Source
} else {
    $sqlcmdPath = 'C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\SQLCMD.EXE'
}
if (-not (Test-Path $sqlcmdPath)) {
    throw "sqlcmd not found. Looked on PATH and at $sqlcmdPath."
}

$sqlAuth = -not [string]::IsNullOrWhiteSpace($User)
if ($sqlAuth) {
    $authArgs = @('-U', $User, '-P', $Password)
} else {
    $authArgs = @('-E')
}

function Invoke-SqlFile {
    param(
        [Parameter(Mandatory)] [string] $Path,
        [Parameter(Mandatory)] [string] $InitialCatalog
    )

    $name = Split-Path -Leaf $Path
    Write-Host ("  {0}" -f $name) -ForegroundColor DarkGray

    & $sqlcmdPath -S $Server -d $InitialCatalog @authArgs -b -I -f 65001 -v DbName=$Database -i $Path
    if ($LASTEXITCODE -ne 0) {
        throw "$name failed (sqlcmd exit $LASTEXITCODE)."
    }
}

function Invoke-SqlFolder {
    param(
        [Parameter(Mandatory)] [string] $Folder,
        [string[]] $Exclude = @()
    )

    $path = Join-Path $root $Folder
    if (-not (Test-Path $path)) { return }

    $files = Get-ChildItem -Path $path -Filter *.sql | Sort-Object Name
    foreach ($f in $files) {
        if ($Exclude -contains $f.Name) {
            Write-Host ("  {0}  (skipped)" -f $f.Name) -ForegroundColor DarkYellow
            continue
        }
        Invoke-SqlFile -Path $f.FullName -InitialCatalog $Database
    }
}

Write-Host ""
Write-Host "ECommerceSaaS  ->  $Server" -ForegroundColor Cyan
Write-Host ""

if ($Recreate -and $sqlAuth) {
    throw "-Recreate is not supported with SQL authentication: drop and create the database in the Azure portal."
}

if ($Recreate) {
    Write-Host "Dropping $Database" -ForegroundColor Yellow
    $drop = @"
IF DB_ID(N'$Database') IS NOT NULL
BEGIN
    ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$Database];
END
"@
    & $sqlcmdPath -S $Server -d master -E -b -Q $drop
    if ($LASTEXITCODE -ne 0) { throw "Drop failed (sqlcmd exit $LASTEXITCODE)." }
}

if ($sqlAuth) {
    Write-Host "Database  (exists already - create step skipped)" -ForegroundColor Cyan
} else {
    Write-Host "Database" -ForegroundColor Cyan
    Invoke-SqlFile -Path (Join-Path $root 'Scripts\00_CreateDatabase.sql') -InitialCatalog 'master'
}

Write-Host "Tables" -ForegroundColor Cyan
Invoke-SqlFolder -Folder 'Tables'

Write-Host "Migrations" -ForegroundColor Cyan
Invoke-SqlFolder -Folder 'Migrations'

Write-Host "Indexes" -ForegroundColor Cyan
Invoke-SqlFolder -Folder 'Indexes'

Write-Host "Seed" -ForegroundColor Cyan
if ($IncludeDemoData) {
    Invoke-SqlFolder -Folder 'Seed'
} else {
    Invoke-SqlFolder -Folder 'Seed' -Exclude @('03_DemoAccount.sql', '06_DemoCatalog.sql', '08_DemoStock.sql')
}

Write-Host ""
Write-Host "Done." -ForegroundColor Green
if (-not $IncludeDemoData) {
    Write-Host "Demo data was not applied. Re-run with -IncludeDemoData to add it." -ForegroundColor DarkGray
}
Write-Host ""
