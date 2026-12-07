param( # Paramètres du paquet client local Windows.
    [string]$DossierSortie = "artifacts/paquet-client-win-x64", # Dossier local où déposer le client compilé.
    [string]$UrlApiParDefaut = "http://localhost:5080" # Adresse initiale modifiable par chaque membre du groupe.
)

$ErrorActionPreference = "Stop" # Arrête immédiatement la préparation en cas d'erreur de compilation.
$racineDepot = Split-Path -Parent $PSScriptRoot # Récupère la racine du dépôt.
Set-Location $racineDepot # Se place à la racine pour exécuter dotnet publish.

$cibleComplete = Join-Path $racineDepot $DossierSortie # Calcule le chemin absolu du paquet local.
if (Test-Path -LiteralPath $cibleComplete) { # Nettoie un éventuel paquet précédent.
    Remove-Item -LiteralPath $cibleComplete -Recurse -Force # Garantit un dossier propre sans résidus.
}

dotnet publish src/UltimateTalent.Desktop/UltimateTalent.Desktop.csproj `
    --configuration Release `
    --runtime win-x64 `
    --self-contained false `
    --output $cibleComplete # Compile et assemble le client Windows localement sans publication externe.
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE } # Propage tout code d'échec de MSBuild.

[System.IO.File]::WriteAllText((Join-Path $cibleComplete "api-url.txt"), $UrlApiParDefaut, [System.Text.Encoding]::UTF8) # Crée le fichier d'adresse API lu par App.axaml.cs.

$scriptLancement = @"
@echo off
REM Lance le client UltimateTalent en lisant l'adresse dans api-url.txt (ou ULTIMATETALENT_API_URL si définie).
set DOTNET_ROLL_FORWARD=Major
start "" "%~dp0UltimateTalent.Desktop.exe"
"@ # Prépare un lanceur double-cliquable pour les postes ayant .NET 8 ou plus récent.
[System.IO.File]::WriteAllText((Join-Path $cibleComplete "Lancer-UltimateTalent.cmd"), $scriptLancement, [System.Text.Encoding]::ASCII) # Écrit le lanceur local.

Write-Host "Paquet client local prêt dans : $cibleComplete" # Indique l'emplacement final.
Write-Host "Modifiez api-url.txt pour pointer vers le serveur commun du groupe." # Rappelle comment changer d'API.
