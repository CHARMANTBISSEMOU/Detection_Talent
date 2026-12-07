$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")
dotnet ef database update `
    --project src/UltimateTalent.Infrastructure `
    --startup-project src/UltimateTalent.Api
