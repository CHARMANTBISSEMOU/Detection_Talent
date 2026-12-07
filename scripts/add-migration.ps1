param([Parameter(Mandatory = $true)][string]$Name)
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")
dotnet tool restore
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet tool run dotnet-ef migrations add $Name `
    --project src/UltimateTalent.Infrastructure `
    --startup-project src/UltimateTalent.Api `
    --output-dir Persistence/Migrations
exit $LASTEXITCODE
