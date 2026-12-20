[CmdletBinding()]
param(
    [string] $FlutterHome = 'H:\Tools\flutter',
    # Baked into the site so a visitor lands on the shop, never on the shop-code screen. '' asks for a code.
    [string] $ShopCode = 'NGS'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$mobile = $PSScriptRoot
$wwwroot = Join-Path (Split-Path -Parent $mobile) 'backend\src\ECommerceSaaS.Api\wwwroot'

$env:PATH = "$FlutterHome\bin;$env:PATH"
$env:PUB_CACHE = 'H:\PubCache'

Write-Host "Building the web app" -ForegroundColor Cyan
Push-Location $mobile
try {
    $googleClientId = ''
    $payloadKey = ''
    $apiProject = Join-Path (Split-Path -Parent $mobile) 'backend\src\ECommerceSaaS.Api'
    # The site is served by the API itself, so it seals its traffic with the same key the API has in user-secrets.
    $secrets = & dotnet user-secrets list --project $apiProject 2>$null
    foreach ($line in $secrets) {
        if ($line -match '^Auth:GoogleClientId\s*=\s*(.+)$') { $googleClientId = $Matches[1].Trim() }
        if ($line -match '^PayloadEncryption:Key\s*=\s*(.+)$') { $payloadKey = $Matches[1].Trim() }
    }
    if ($googleClientId) { Write-Host "Google sign-in: on" } else { Write-Host "Google sign-in: off (set Auth:GoogleClientId in the API's user-secrets to turn it on)" }
    if ($payloadKey) { Write-Host "Sealed traffic: on" } else { Write-Host "Sealed traffic: off (set PayloadEncryption:Key in the API's user-secrets to turn it on)" }

    Write-Host "Shop: $(if ($ShopCode) { $ShopCode } else { 'asked on first open' })"
    & cmd /c "flutter build web --release --dart-define=GOOGLE_CLIENT_ID=$googleClientId --dart-define=SHOP_CODE=$ShopCode --dart-define=PAYLOAD_KEY=$payloadKey 2>&1" | Write-Host
    if ($LASTEXITCODE -ne 0) { throw "flutter build web failed ($LASTEXITCODE)." }
}
finally {
    Pop-Location
}

Write-Host "Publishing to $wwwroot" -ForegroundColor Cyan

if (Test-Path $wwwroot) {
    Get-ChildItem $wwwroot -Force | Remove-Item -Recurse -Force
} else {
    New-Item -ItemType Directory -Force -Path $wwwroot | Out-Null
}
Copy-Item (Join-Path $mobile 'build\web\*') $wwwroot -Recurse -Force

$count = (Get-ChildItem $wwwroot -Recurse -File).Count
Write-Host ""
Write-Host "Done - $count files published." -ForegroundColor Green
Write-Host "Start the API so the phone can reach it:" -ForegroundColor DarkGray
Write-Host "  dotnet run --project backend\src\ECommerceSaaS.Api --urls http://0.0.0.0:5080 --no-launch-profile" -ForegroundColor DarkGray
Write-Host ""
