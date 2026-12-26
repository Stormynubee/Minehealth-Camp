# Provision the standalone Camp host. Only the server policy digest is printed.
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Run with PowerShell 7 on the Windows host.' }
$homeDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'MinehealthCamp'
$null = New-Item -Path $homeDir -ItemType Directory -Force
$path = Join-Path $homeDir 'camp-public-owner.dpapi'
$scope = [System.Security.Cryptography.DataProtectionScope]::CurrentUser
$utf8 = [Text.Encoding]::UTF8
if (Test-Path -LiteralPath $path) {
    $seed = $utf8.GetString([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($path), $null, $scope))
    if ($seed -cnotmatch '^[a-f0-9]{32}$') { throw 'Invalid host profile. No files changed.' }
} else {
    $seed = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(16)).ToLowerInvariant()
    $sealed = [Security.Cryptography.ProtectedData]::Protect($utf8.GetBytes($seed), $null, $scope)
    $stream = [IO.File]::Open($path, [IO.FileMode]::CreateNew)
    try { $stream.Write($sealed, 0, $sealed.Length) } finally { $stream.Dispose() }
}
function Get-CampDigest([string]$Text) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($utf8.GetBytes($Text))).ToLowerInvariant()
}
$auth = Get-CampDigest ('camp-duo-owner:' + $seed)
Get-CampDigest $auth
