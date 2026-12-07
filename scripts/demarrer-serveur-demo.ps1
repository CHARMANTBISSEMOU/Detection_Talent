param( # Paramètres facultatifs du démarrage local de démonstration.
    [string]$NomBase = "ultimatetalent_demo", # Nom de la base PostgreSQL dédiée à la démonstration.
    [int]$PortPostgres = 5432, # Port TCP local de PostgreSQL.
    [string]$UrlApi = "http://localhost:5080", # Adresse d'écoute locale de l'API ASP.NET Core.
    [string]$DossierBinairesPostgres, # Permet de choisir les binaires PostgreSQL du poste qui héberge la démo.
    [string]$DossierDonnees = (Join-Path $env:LOCALAPPDATA 'UltimateTalent'), # Isole les données lorsqu'un autre serveur de démonstration est testé.
    [switch]$ReinitialiserBaseVierge, # Crée une base de test distincte pour vérifier l'installation complète.
    [switch]$ArrierePlan # Garde l'API active après la fermeture du terminal de lancement.
)

$ErrorActionPreference = "Stop" # Interrompt immédiatement le script en cas d'erreur.
$ProgressPreference = 'SilentlyContinue' # Evite les mises à jour de progression pendant les contrôles HTTP.
$racineDepot = Split-Path -Parent $PSScriptRoot # Remonte à la racine du dépôt UltimateTalent.
Set-Location $racineDepot # Exécute toutes les commandes depuis la racine du projet.
$adresseControle = "$($UrlApi.TrimEnd('/'))/api/v1/health" # Définit le point de contrôle de l'API locale.
if ($ReinitialiserBaseVierge) { $NomBase = 'ultimatetalent_demo_test_' + [guid]::NewGuid().ToString('N') } # Préserve la base de démonstration existante.

$etatExistant = $null # Cherche si une instance répond déjà sur l'adresse demandée.
try { $etatExistant = Invoke-RestMethod -Uri $adresseControle -TimeoutSec 2 } catch {} # Seuls les retours HTTP valides comptent ici.
if ($etatExistant.databaseReachable -and -not $ReinitialiserBaseVierge) { # Détecte une instance saine avant de relancer PostgreSQL.
    Write-Host "L'API UltimateTalent est deja disponible sur $UrlApi." # Informe que le serveur demandé est déjà prêt.
    Write-Host "Swagger : $($UrlApi.TrimEnd('/'))/swagger" # Affiche le lien de l'instance déjà ouverte.
    exit 0 # Garde le serveur actuel en place.
}

$dossierLocal = [IO.Path]::GetFullPath($DossierDonnees) # Résout le dossier choisi pour les données et journaux.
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
        if (-not (Test-Path -LiteralPath (Join-Path $dossierCluster "PG_VERSION"))) { # Initialise le cluster au premier passage.
            & (Join-Path $binairesPostgres "initdb.exe") -D $dossierCluster -U ultimatetalent -A scram-sha-256 --pwfile=$fichierMotDePasse -E UTF8 --locale=C | Out-Null # Crée le cluster UTF-8.
            if ($LASTEXITCODE -ne 0) { throw "Impossible d'initialiser PostgreSQL." } # Conserve la cause réelle de l'échec.
        }
        $journalPg = Join-Path $dossierLocal "postgres.log" # Journal local de PostgreSQL.
        $argumentsPostgres = 'start -D "{0}" -l "{1}" -o "-p {2} -h 127.0.0.1" -w -t 60' -f $dossierCluster, $journalPg, $PortPostgres # Attend que PostgreSQL soit prêt sur l'interface locale.
        $journalLancementPg = Join-Path $dossierLocal 'postgres-demarrage.log' # Sépare la sortie du lanceur de celle de PostgreSQL.
        $commandePg = Start-Process -FilePath (Join-Path $binairesPostgres 'pg_ctl.exe') -ArgumentList $argumentsPostgres -WindowStyle Hidden -PassThru -RedirectStandardOutput $journalLancementPg -RedirectStandardError "$journalLancementPg.erreurs" # Laisse les journaux dans des fichiers, hors du tube du terminal.
        if (-not $commandePg.WaitForExit(70000)) { throw "Delai de demarrage PostgreSQL depasse. Consultez $journalLancementPg et $journalPg." } # Attend le lanceur seul, même si ses descendants restent actifs.
        & (Join-Path $binairesPostgres 'pg_ctl.exe') status -D $dossierCluster | Out-Null # Interroge le cluster effectivement lancé, y compris sur Windows PowerShell 5.1.
        if ($LASTEXITCODE -ne 0) { throw "Impossible de démarrer PostgreSQL. Consultez $journalLancementPg et $journalPg." } # Signale un échec confirmé du cluster.
    } else {
        throw "Aucun serveur PostgreSQL actif sur le port $PortPostgres et binaires locaux absents. Ouvrez Docker Desktop (scripts/init-db.ps1) ou installez PostgreSQL 16." # Explique le prérequis manquant.
    }
}

$chaineConnexion = "Host=127.0.0.1;Port=$PortPostgres;Database=$NomBase;Username=ultimatetalent;Password=$motDePasse" # Construit la chaîne Npgsql.
$env:ConnectionStrings__Default = $chaineConnexion # Transmet la connexion au processus enfant sans modifier les User Secrets.
$env:BaseDeDonnees__PeuplerDemonstration = 'true' # Applique les migrations et charge les effectifs ainsi que leurs clips.
$env:ASPNETCORE_ENVIRONMENT = 'Development' # Autorise la saisie locale sur le poste de démonstration.
$env:ASPNETCORE_URLS = $UrlApi # Fixe l'adresse sans dépendre du profil de lancement de l'IDE.
Write-Host "Démarrage de l'API UltimateTalent sur $UrlApi (base PostgreSQL : $NomBase)..." # Informe l'utilisateur.
if (-not $ArrierePlan) { # Permet de consulter les journaux dans le terminal si ce mode est préféré.
    dotnet run --project src/UltimateTalent.Api --no-launch-profile # Lance l'API en utilisant l'adresse définie par le script.
    exit $LASTEXITCODE # Renvoie le résultat du lancement au terminal appelant.
}

$sortieServeur = Join-Path $dossierLocal 'serveur-demo' # Isole le serveur de démonstration des sorties de compilation habituelles.
dotnet build src/UltimateTalent.Api --output $sortieServeur --nologo # Compile et copie les images et vidéos nécessaires au serveur.
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE } # Interrompt le lancement si la compilation échoue.
$journalApi = Join-Path $dossierLocal 'api-demo.log' # Conserve les messages d'information du serveur local.
$journalErreurs = Join-Path $dossierLocal 'api-demo-erreurs.log' # Conserve les exceptions de démarrage séparément.
$assemblyApi = Join-Path $sortieServeur 'UltimateTalent.Api.dll' # Identifie le serveur compilé à exécuter.
$dossierProjetApi = Join-Path $racineDepot 'src/UltimateTalent.Api' # Réutilise les médias personnalisés déjà déposés dans le projet.
$serveur = Start-Process -FilePath dotnet -ArgumentList ('"' + $assemblyApi + '"') -WorkingDirectory $dossierProjetApi -WindowStyle Hidden -PassThru -RedirectStandardOutput $journalApi -RedirectStandardError $journalErreurs # Lance le serveur sans garder le terminal ouvert.
for ($essai = 0; $essai -lt 40; $essai++) { # Attend que l'API ait démarré et terminé ses migrations.
    if ($serveur.HasExited) { throw "L'API s'est arretee au demarrage. Consultez $journalErreurs." } # Signale l'échec avec le journal correspondant.
    try { $etat = Invoke-RestMethod -Uri $adresseControle -TimeoutSec 2 } catch { $etat = $null } # Vérifie aussi la connexion effective à PostgreSQL.
    if ($etat.databaseReachable) { # Confirme que le client peut utiliser l'API et sa base.
        Write-Host "API UltimateTalent disponible sur $UrlApi. Journal : $journalApi" # Affiche l'adresse et l'emplacement du journal.
        Write-Host "Swagger : $($UrlApi.TrimEnd('/'))/swagger" # Affiche le lien complet après vérification du serveur.
        exit 0 # Laisse le serveur fonctionner en arrière-plan.
    }
    Start-Sleep -Milliseconds 500 # Évite de saturer le serveur pendant son initialisation.
}
throw "L'API ne repond pas apres demarrage. Consultez $journalApi et $journalErreurs." # Donne les informations nécessaires pour poursuivre le diagnostic.
