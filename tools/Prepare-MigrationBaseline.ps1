[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][ValidateScript({Test-Path -LiteralPath $_ -PathType Leaf})][string]$DatabasePath,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$SqliteCli = 'sqlite3'
)
$ErrorActionPreference = 'Stop'
$cli = Get-Command $SqliteCli -ErrorAction SilentlyContinue
if (-not $cli) { throw "SQLite CLI '$SqliteCli' was not found. Install sqlite3 and pass -SqliteCli if needed." }
$db = (Resolve-Path -LiteralPath $DatabasePath).Path
$out = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $out | Out-Null
$stamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
$copy = Join-Path $out "ashkan-office-baseline-$stamp.db"
$schemaFile = Join-Path $out "ashkan-office-schema-$stamp.sql"
$reportFile = Join-Path $out "ashkan-office-baseline-$stamp.json"

# SQLite's online backup command creates a consistent copy; it is safer than a raw file copy
# when WAL mode is enabled. The source database is never modified.
$backupCommand = ".backup '$($copy.Replace("'", "''"))'"
& $cli.Source $db $backupCommand
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $copy)) { throw 'SQLite backup command failed.' }
$integrity = (& $cli.Source -readonly $copy 'PRAGMA integrity_check;') -join "`n"
if ($LASTEXITCODE -ne 0 -or $integrity.Trim() -ne 'ok') { Remove-Item -LiteralPath $copy -Force -ErrorAction SilentlyContinue; throw "Integrity check failed: $integrity" }
$schema = (& $cli.Source -readonly $copy '.schema --indent') -join "`n"
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($schema)) { throw 'Could not export SQLite schema.' }
[IO.File]::WriteAllText($schemaFile, $schema + "`n", [Text.UTF8Encoding]::new($false))
$tables = (& $cli.Source -readonly $copy "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;")
$hash = (Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash
$report = [ordered]@{
    product = 'Ashkan Office'; createdAtUtc = [DateTime]::UtcNow.ToString('o')
    sourceDatabase = $db; snapshotDatabase = $copy; schemaFile = $schemaFile
    integrityCheck = $integrity.Trim(); sha256 = $hash; tables = @($tables)
    migrationHistoryTablePresent = @($tables) -contains '__EFMigrationsHistory'
    note = 'Inspection snapshot only. No migration was applied and the source database was not changed.'
}
$report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $reportFile -Encoding utf8
Write-Host "Baseline inspection snapshot created:" -ForegroundColor Green
Write-Host "  Database: $copy"
Write-Host "  Schema:   $schemaFile"
Write-Host "  Report:   $reportFile"
Write-Host "  SHA-256:  $hash"
Write-Host 'No schema changes or migration-history writes were performed.' -ForegroundColor Yellow
