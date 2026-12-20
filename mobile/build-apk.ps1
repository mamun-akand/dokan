[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $ApiUrl,
    [string] $ShopCode = 'NGS',
    [string] $GoogleClientId = '',
    # Same passphrase as the API's PayloadEncryption:Key. Empty ships an app that talks plain JSON.
    [string] $PayloadKey = '',
    [string] $FlutterHome = 'H:\Tools\flutter',
    # One fat APK for every CPU (three times the size) instead of one per CPU type.
    [switch] $Fat
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$env:JAVA_HOME = 'H:\Tools\jdk\jdk-17.0.20.1+1'
$env:ANDROID_HOME = 'H:\Tools\android-sdk'
$env:GRADLE_USER_HOME = 'H:\GradleCache'
$env:Path = "$env:JAVA_HOME\bin;$FlutterHome\bin;$env:Path"

Push-Location $PSScriptRoot
try {
    $defines = @("--dart-define=API_BASE_URL=$ApiUrl", "--dart-define=SHOP_CODE=$ShopCode", "--dart-define=GOOGLE_CLIENT_ID=$GoogleClientId", "--dart-define=PAYLOAD_KEY=$PayloadKey")
    Write-Host "Sealed traffic: $(if ($PayloadKey) { 'on' } else { 'off (pass -PayloadKey to turn it on)' })"
    # Obfuscated Dart with the symbols kept aside: smaller, and a crash in the field can still be read.
    $shrink = @('--obfuscate', '--split-debug-info=build\symbols')
    $buildArgs = @('build', 'apk', '--release') + $defines + $shrink
    if (-not $Fat) { $buildArgs += '--split-per-abi' }

    # Through cmd so a warning on stderr is not mistaken for a failure under strict mode.
    & cmd /c "flutter $($buildArgs -join ' ') 2>&1" | Write-Host
    if ($LASTEXITCODE -ne 0) { throw "flutter build failed ($LASTEXITCODE)" }

    $out = Join-Path $PSScriptRoot '..\dist'
    New-Item -ItemType Directory -Force $out | Out-Null
    $stamp = Get-Date -Format yyyy-MM-dd

    if ($Fat) {
        $built = @{ 'build\app\outputs\flutter-apk\app-release.apk' = "Dokan-$stamp.apk" }
    } else {
        # arm64 is every phone from about 2016 on; armeabi-v7a the older ones; x86_64 is emulators - not shipped.
        $built = @{
            'build\app\outputs\flutter-apk\app-arm64-v8a-release.apk'   = "Dokan-$stamp-arm64.apk"
            'build\app\outputs\flutter-apk\app-armeabi-v7a-release.apk' = "Dokan-$stamp-arm32.apk"
        }
    }

    foreach ($pair in $built.GetEnumerator()) {
        $target = Join-Path $out $pair.Value
        Copy-Item $pair.Key $target -Force
        $mb = [math]::Round((Get-Item $target).Length / 1MB, 1)
        Write-Host "APK: $(Resolve-Path $target)  ($mb MB)" -ForegroundColor Green
    }
} finally {
    Pop-Location
}
