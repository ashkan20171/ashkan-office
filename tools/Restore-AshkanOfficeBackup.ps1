[CmdletBinding(SupportsShouldProcess=$true)]
param(
  [Parameter(Mandatory=$true)][string]$ArchivePath,
  [string]$DatabasePath = "backend/src/Ashkan.Office.Api/ashkan-office.db",
  [string]$AttachmentsPath = "backend/src/Ashkan.Office.Api/App_Data/letter-attachments",
  [string]$SqliteCli = "sqlite3"
)
$ErrorActionPreference = 'Stop'
$archive = (Resolve-Path $ArchivePath).Path
$dbTarget = [IO.Path]::GetFullPath($DatabasePath)
$attachmentsTarget = [IO.Path]::GetFullPath($AttachmentsPath)
if (-not (Test-Path $dbTarget)) { throw "Database target does not exist: $dbTarget. Run the API once or pass the correct path." }
if (-not (Get-Command $SqliteCli -ErrorAction SilentlyContinue)) { throw "sqlite3 CLI was not found. Install SQLite command-line tools or pass -SqliteCli with its full path." }
$stage = Join-Path ([IO.Path]::GetTempPath()) ("ashkan-restore-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
try {
  Expand-Archive -LiteralPath $archive -DestinationPath $stage -Force
  $manifestPath = Join-Path $stage 'manifest.json'
  $stagedDb = Join-Path $stage 'database/ashkan-office.db'
  if (-not (Test-Path $manifestPath) -or -not (Test-Path $stagedDb)) { throw 'Archive is missing manifest.json or database/ashkan-office.db.' }
  $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
  if ($manifest.product -ne 'Ashkan Office' -or $manifest.formatVersion -ne 1) { throw 'Unsupported backup manifest.' }
  $integrity = (& $SqliteCli $stagedDb 'PRAGMA integrity_check;' | Out-String).Trim()
  if ($LASTEXITCODE -ne 0 -or $integrity -ne 'ok') { throw "SQLite integrity validation failed: $integrity" }

  $timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
  $safetyDb = "$dbTarget.pre-restore-$timestamp"
  $safetyAttachments = "$attachmentsTarget.pre-restore-$timestamp"
  if (-not $PSCmdlet.ShouldProcess($dbTarget, 'Stop API first, then replace database and attachments from validated backup')) { return }
  Copy-Item -LiteralPath $dbTarget -Destination $safetyDb
  $hadAttachments = Test-Path $attachmentsTarget
  if ($hadAttachments) { Copy-Item -LiteralPath $attachmentsTarget -Destination $safetyAttachments -Recurse }
  try {
    Copy-Item -LiteralPath $stagedDb -Destination $dbTarget -Force
    if (Test-Path $attachmentsTarget) { Remove-Item -LiteralPath $attachmentsTarget -Recurse -Force }
    $stagedAttachments = Join-Path $stage 'letter-attachments'
    if (Test-Path $stagedAttachments) { Copy-Item -LiteralPath $stagedAttachments -Destination $attachmentsTarget -Recurse }
    else { New-Item -ItemType Directory -Path $attachmentsTarget -Force | Out-Null }
    $finalCheck = (& $SqliteCli $dbTarget 'PRAGMA integrity_check;' | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $finalCheck -ne 'ok') { throw "Restored database failed integrity check: $finalCheck" }
  }
  catch {
    Copy-Item -LiteralPath $safetyDb -Destination $dbTarget -Force
    if (Test-Path $attachmentsTarget) { Remove-Item -LiteralPath $attachmentsTarget -Recurse -Force }
    if ($hadAttachments -and (Test-Path $safetyAttachments)) { Copy-Item -LiteralPath $safetyAttachments -Destination $attachmentsTarget -Recurse }
    throw
  }
  Write-Host "Restore completed. Safety copies: $safetyDb ; $safetyAttachments" -ForegroundColor Green
  Write-Host 'Start the API and verify /health, correspondence, and attachment downloads.'
}
finally { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
