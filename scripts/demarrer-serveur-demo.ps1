param( # Paramètres facultatifs du démarrage local de démonstration.
    [string]$NomBase = "ultimatetalent_demo", # Nom de la base PostgreSQL dédiée à la démonstration.
    [int]$PortPostgres = 5432, # Port TCP local de PostgreSQL.
    [string]$UrlApi = "http://localhost:5080", # Adresse d'écoute locale de l'API ASP.NET Core.
    [string]$DossierBinairesPostgres, # Permet de choisir les binaires PostgreSQL du poste qui héberge la démo.
    [switch]$ReinitialiserBaseVierge # Permet de repartir d'une base vierge pour vérifier l'installation complète.
)

$ErrorActionPreference = "Stop" # Interrompt immédiatement le script en cas d'erreur.
$racineDepot = Split-Path -Parent $PSScriptRoot # Remonte à la racine du dépôt UltimateTalent.
Set-Location $racineDepot # Exécute toutes les commandes depuis la racine du projet.

$dossierLocal = Join-Path $env:LOCALAPPDATA "UltimateTalent" # Dossier local hors dépôt pour les données et journaux.
New-Item -ItemType Directory -Force -Path $dossierLocal | Out-Null # Crée le dossier local s'il n'existe pas encore.
$fichierMotDePasse = Join-Path $dossierLocal "pgpass.txt" # Conserve le mot de passe aléatoire local de développement.

if (-not (Test-Path -LiteralPath $fichierMotDePasse)) { # Génère un secret aléatoire uniquement au premier lancement.
    $octets = [byte[]]::new(16) # Prépare 16 octets cryptographiques.
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($octets) # Remplit avec de l'aléa fort.
    $secret = [BitConverter]::ToString($octets).Replace("-", "").ToLowerInvariant() # Convertit en chaîne hexadécimale.
    [System.IO.File]::WriteAllText($fichierMotDePasse, $secret, [System.Text.Encoding]::ASCII) # Écrit sans BOM.
}
$motDePasse = [System.IO.File]::ReadAllText($fichierMotDePasse).Trim() # Relit le mot de passe local.

$portOuvert = Get-NetTCPConnection -LocalPort $PortPostgres -State Listen -ErrorAction SilentlyContinue # Vérifie si PostgreSQL écoute déjà.
if (-not $portOuvert) { # Démarre PostgreSQL localement s'il n'est pas encore actif.
    $commandePostgres = Get-Command pg_ctl.exe -ErrorAction SilentlyContinue # Détecte une installation PostgreSQL accessible dans le PATH.
    $dossierPostgresStandard = Join-Path $env:ProgramFiles 'PostgreSQL\16\bin' # Prévoit le chemin de l'installateur PostgreSQL 16 pour Windows.
    $dossierPostgresExistant = Join-Path $env:LOCALAPPDATA 'Temp\ultimatetalent-db-verification\package\native\bin' # Préserve l'installation portable déjà utilisée sur le poste de développement.
    $dossierPostgresPath = if ($commandePostgres) { Split-Path -Parent $commandePostgres.Source } # Récupère le dossier des binaires détectés.
    $binairesPostgres = @($DossierBinairesPostgres, $dossierPostgresPath, $dossierPostgresStandard, $dossierPostgresExistant) | Where-Object { $_ -and (Test-Path -LiteralPath (Join-Path $_ 'pg_ctl.exe')) -and (Test-Path -LiteralPath (Join-Path $_ 'initdb.exe')) } | Select-Object -First 1 # Retient un dossier complet.
    if ($binairesPostgres) { # Utilise les binaires PostgreSQL disponibles sur le poste.
        $dossierCluster = Join-Path $dossierLocal "pgdata16" # Emplacement du cluster de développement.
        if ($ReinitialiserBaseVierge -and (Test-Path -LiteralPath $dossierCluster)) { # Réinitialise le cluster si une base vierge est demandée.
            Remove-Item -LiteralPath $dossierCluster -Recurse -Force # Supprime l'ancien cluster local de test.
        }
        if (-not (Test-Path -LiteralPath (Join-Path $dossierCluster "PG_VERSION"))) { # Initialise le cluster au premier passage.
            & (Join-Path $binairesPostgres "initdb.exe") -D $dossierCluster -U ultimatetalent -A scram-sha-256 --pwfile=$fichierMotDePasse -E UTF8 --locale=C | Out-Null # Crée le cluster UTF-8.
            if ($LASTEXITCODE -ne 0) { throw "Impossible d'initialiser PostgreSQL." } # Conserve la cause réelle de l'échec.
        }
        $journalPg = Join-Path $dossierLocal "postgres.log" # Journal local de PostgreSQL.
        & (Join-Path $binairesPostgres "pg_ctl.exe") start -D $dossierCluster -l $journalPg -o "-p $PortPostgres -h 127.0.0.1" -w | Out-Null # Démarre PostgreSQL sur 127.0.0.1 uniquement.
        if ($LASTEXITCODE -ne 0) { throw "Impossible de démarrer PostgreSQL. Consultez $journalPg." } # Rend le diagnostic accessible.
    } else {
        throw "Aucun serveur PostgreSQL actif sur le port $PortPostgres et binaires locaux absents. Ouvrez Docker Desktop (scripts/init-db.ps1) ou installez PostgreSQL 16." # Explique le prérequis manquant.
    }
}

$chaineConnexion = "Host=127.0.0.1;Port=$PortPostgres;Database=$NomBase;Username=ultimatetalent;Password=$motDePasse" # Construit la chaîne Npgsql.
dotnet user-secrets set "ConnectionStrings:Default" $chaineConnexion --project src/UltimateTalent.Api | Out-Null # Enregistre la connexion dans User Secrets.
dotnet user-secrets set "BaseDeDonnees:Initialiser" "true" --project src/UltimateTalent.Api | Out-Null # Active MigrateAsync au démarrage.
dotnet user-secrets set "BaseDeDonnees:PeuplerDemonstration" "true" --project src/UltimateTalent.Api | Out-Null # Active les 3 équipes fictives sans doublon.

$env:ASPNETCORE_ENVIRONMENT = "Development" # Charge les User Secrets et autorise la saisie locale sur 127.0.0.1.
Write-Host "Démarrage de l'API UltimateTalent sur $UrlApi (base PostgreSQL : $NomBase)..." # Informe l'utilisateur.
dotnet run --project src/UltimateTalent.Api --urls $UrlApi # Lance l'API au premier plan sur le port demandé.
