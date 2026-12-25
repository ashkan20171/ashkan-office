[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]*$')]
    [string]$MigrationName
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\backend\src\Ashkan.Office.Api'
$project = [System.IO.Path]::GetFullPath($project)

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET SDK was not found. Install the .NET 10 SDK before generating migrations.'
}

Push-Location $project
try {
    $sdk = dotnet --version
    if ($LASTEXITCODE -ne 0 -or -not $sdk.StartsWith('10.')) {
        throw "This project targets .NET 10. Detected SDK: $sdk"
    }

    $efVersion = dotnet ef --version 2>$null
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'Installing dotnet-ef 10.0.0 globally...' -ForegroundColor Cyan
        dotnet tool install --global dotnet-ef --version 10.0.0
        if ($LASTEXITCODE -ne 0) { throw 'Could not install dotnet-ef 10.0.0.' }
    }

    dotnet restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed.' }

    dotnet build --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed. No migration was generated.' }

    dotnet ef migrations add $MigrationName --output-dir Data/Migrations
    if ($LASTEXITCODE -ne 0) { throw 'Migration generation failed.' }

    dotnet ef migrations list
    if ($LASTEXITCODE -ne 0) { throw 'Could not list generated migrations.' }

    Write-Host ''
    Write-Host 'Migration source generated. Review Up/Down, indexes, foreign keys, and SQLite rebuild operations.' -ForegroundColor Green
    Write-Host 'Do NOT apply this migration to an existing EnsureCreated database until following docs/DATABASE-MIGRATIONS.md.' -ForegroundColor Yellow
}
finally {
    Pop-Location
}
