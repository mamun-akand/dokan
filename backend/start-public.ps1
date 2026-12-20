Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$log = 'H:\Tools\cloudflared.log'

if (-not (Get-Process ECommerceSaaS.Api -ErrorAction SilentlyContinue)) {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    Start-Process -WindowStyle Hidden -FilePath dotnet -ArgumentList 'run --project src\ECommerceSaaS.Api --urls http://0.0.0.0:5080 --no-launch-profile' -WorkingDirectory (Join-Path $root 'backend')
    Write-Host 'API starting on :5080'
}

Get-Process cloudflared -ErrorAction SilentlyContinue | Stop-Process -Force
if (Test-Path $log) { Remove-Item $log }
Start-Process -WindowStyle Hidden -FilePath 'H:\Tools\cloudflared.exe' -ArgumentList 'tunnel','--url','http://localhost:5080','--no-autoupdate' -RedirectStandardError $log
Start-Sleep 10
$url = (Select-String -Path $log -Pattern 'https://[a-z0-9-]+\.trycloudflare\.com' | Select-Object -First 1).Matches.Value
Write-Host ""
Write-Host "Public address: $url" -ForegroundColor Green
Write-Host "Give this to the tester (Server link on the login screen) or build with:"
Write-Host "  mobile\build-apk.ps1 -ApiUrl $url"
