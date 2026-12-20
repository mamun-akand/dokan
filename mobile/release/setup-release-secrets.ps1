# One-time: give GitHub Actions what it needs to build, sign and publish the app (see
# .github/workflows/release-apk.yml). Safe to run again - every value is simply overwritten.
#
#   mobile\release\setup-release-secrets.ps1 -ReleasesToken github_pat_... -PayloadKey <API PayloadEncryption:Key>
#
# ReleasesToken: a fine-grained personal access token (github.com -> Settings -> Developer settings ->
# Fine-grained tokens) for the single repo mamun-akand/dokan-releases with Contents: Read and write.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $ReleasesToken,
    [Parameter(Mandatory)] [string] $PayloadKey,
    [string] $ApiUrl = 'https://dokan-service.azurewebsites.net',
    [string] $ShopCode = 'NGS',
    [string] $GoogleClientId = '',
    [string] $Repo = 'mamun-akand/ECommerceSaaS'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$android = Join-Path $PSScriptRoot '..\android'
$keystore = Join-Path $android 'dokan-release.jks'
$keyProperties = Join-Path $android 'key.properties'
$googleServices = Join-Path $android 'app\google-services.json'

if (-not (Test-Path $keystore)) { throw "Keystore not found: $keystore" }
if (-not (Test-Path $keyProperties)) { throw "key.properties not found: $keyProperties" }

$password = (Get-Content $keyProperties | Where-Object { $_ -like 'storePassword=*' }) -replace '^storePassword=', ''
if (-not $password) { throw 'storePassword missing from key.properties' }

$keystoreBase64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($keystore))

Write-Host "Secrets -> $Repo"
gh secret set ANDROID_KEYSTORE_BASE64 --repo $Repo --body $keystoreBase64
gh secret set ANDROID_KEYSTORE_PASSWORD --repo $Repo --body $password
gh secret set PAYLOAD_KEY --repo $Repo --body $PayloadKey
gh secret set RELEASES_TOKEN --repo $Repo --body $ReleasesToken
if (Test-Path $googleServices) {
    $googleServicesBase64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($googleServices))
    gh secret set GOOGLE_SERVICES_BASE64 --repo $Repo --body $googleServicesBase64
} else {
    Write-Warning "No google-services.json - release builds will not receive push notifications until it is added."
}

Write-Host "Variables -> $Repo"
gh variable set API_BASE_URL --body $ApiUrl --repo $Repo
gh variable set SHOP_CODE --body $ShopCode --repo $Repo
if ($GoogleClientId) { gh variable set GOOGLE_CLIENT_ID --body $GoogleClientId --repo $Repo }

Write-Host "Download page -> GitHub Pages on mamun-akand/dokan-releases (main branch, root)"
try {
    gh api --method POST repos/mamun-akand/dokan-releases/pages -f 'source[branch]=main' -f 'source[path]=/' | Out-Null
} catch {
    Write-Host '  (already enabled or the repo has no commit yet - the first release creates one; then run this script again)'
}

Write-Host ''
Write-Host 'Done. Release with:' -ForegroundColor Green
Write-Host '  bump version in mobile\pubspec.yaml (e.g. 1.2.0+3), commit, then'
Write-Host '  git tag -a v1.2.0 -m "What changed (English, then Bengali)"'
Write-Host '  git push origin v1.2.0'
