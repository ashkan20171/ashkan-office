[CmdletBinding()]
param(
    [string]$ApiProjectPath = "backend/src/Ashkan.Office.Api",
    [string]$EnvironmentName = "Production"
)
$ErrorActionPreference = 'Stop'
$settingsPath = Join-Path $ApiProjectPath 'appsettings.json'
if (-not (Test-Path $settingsPath)) { throw "Could not find $settingsPath" }
$config = Get-Content $settingsPath -Raw | ConvertFrom-Json
$key = $env:Jwt__Key
if ([string]::IsNullOrWhiteSpace($key)) { $key = $config.Jwt.Key }
if ([string]::IsNullOrWhiteSpace($key) -or [Text.Encoding]::UTF8.GetByteCount($key) -lt 64) {
    throw 'Jwt:Key must be supplied and contain at least 64 UTF-8 bytes.'
}
if ($EnvironmentName -eq 'Production' -and $key.Contains('LOCAL_DEVELOPMENT_ONLY')) {
    throw 'Production cannot use the repository development JWT key. Set Jwt__Key securely.'
}
$conn = $env:ConnectionStrings__OfficeDb
if ([string]::IsNullOrWhiteSpace($conn)) { $conn = $config.ConnectionStrings.OfficeDb }
if ([string]::IsNullOrWhiteSpace($conn)) { throw 'ConnectionStrings:OfficeDb is required.' }
$backupDir = $env:Storage__BackupDirectory
if ([string]::IsNullOrWhiteSpace($backupDir)) { $backupDir = $config.Storage.BackupDirectory }
if ([string]::IsNullOrWhiteSpace($backupDir)) { throw 'Storage:BackupDirectory is required.' }
Write-Host 'Production configuration preflight passed.' -ForegroundColor Green
Write-Host 'Reminder: configure HTTPS termination, restricted filesystem ACLs, off-host encrypted backups, and a tested restore procedure.' -ForegroundColor Yellow
