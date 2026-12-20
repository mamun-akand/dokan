[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Password,
    [int] $IterationCount = 100000,
    [int] $SaltSizeBytes  = 16,
    [int] $SubkeySizeBytes = 32
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$salt = New-Object byte[] $SaltSizeBytes
$rng  = New-Object System.Security.Cryptography.RNGCryptoServiceProvider
try   { $rng.GetBytes($salt) }
finally { $rng.Dispose() }

$kdf = [System.Security.Cryptography.Rfc2898DeriveBytes]::new(
    $Password, $salt, $IterationCount, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
try   { $subkey = $kdf.GetBytes($SubkeySizeBytes) }
finally { $kdf.Dispose() }

function Write-UInt32BE([int] $value) {
    $b = [System.BitConverter]::GetBytes([uint32] $value)
    if ([System.BitConverter]::IsLittleEndian) { [array]::Reverse($b) }
    return $b
}

$blob = [System.Collections.Generic.List[byte]]::new()
$blob.Add([byte] 0x01)
$blob.AddRange([byte[]] (Write-UInt32BE 1))
$blob.AddRange([byte[]] (Write-UInt32BE $IterationCount))
$blob.AddRange([byte[]] (Write-UInt32BE $SaltSizeBytes))
$blob.AddRange($salt)
$blob.AddRange($subkey)

[Convert]::ToBase64String($blob.ToArray())
