<#
 Prépare l'environnement de développement :
  1. vérifie les outils (dotnet, docker) ;
  2. crée le fichier .env (mot de passe PostgreSQL saisi par vous) ;
  3. enregistre la chaîne de connexion dans les User Secrets de l'API (hors du code source) ;
  4. restaure les paquets NuGet.
 Usage : powershell -ExecutionPolicy Bypass -File scripts/setup-dev.ps1
#>
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")

foreach ($tool in @("dotnet", "docker")) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "L'outil '$tool' est introuvable. Installez-le puis relancez ce script."
    }
}

if (-not (Test-Path ".env")) {
    $secure = Read-Host "Choisissez un mot de passe PostgreSQL pour le développement" -AsSecureString
    $plain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
    if ([string]::IsNullOrWhiteSpace($plain)) { throw "Le mot de passe ne peut pas être vide." }
    @("POSTGRES_DB=ultimatetalent", "POSTGRES_USER=ultimatetalent", "POSTGRES_PASSWORD=$plain") | Set-Content -Path ".env" -Encoding utf8
    Write-Host ".env créé (ignoré par Git)."
} else {
    Write-Host ".env existe déjà : conservé."
}

$envLines = Get-Content ".env" | Where-Object { $_ -match "=" }
$cfg = @{}
foreach ($l in $envLines) { $k, $v = $l.Split("=", 2); $cfg[$k.Trim()] = $v.Trim() }
$cs = "Host=localhost;Port=5432;Database=$($cfg['POSTGRES_DB']);Username=$($cfg['POSTGRES_USER']);Password=$($cfg['POSTGRES_PASSWORD'])"
dotnet user-secrets set "ConnectionStrings:Default" $cs --project src/UltimateTalent.Api | Out-Null
Write-Host "Chaîne de connexion enregistrée dans les User Secrets."

dotnet restore
Write-Host "Terminé. Lancez scripts/init-db.ps1 pour initialiser PostgreSQL."
