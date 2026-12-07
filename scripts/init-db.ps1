$ErrorActionPreference = 'Stop'

foreach ($tool in @('dotnet', 'docker')) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "Installez '$tool' puis relancez ce script."
    }
}

$lock = [System.Threading.Mutex]::new($false, 'UltimateTalentDevelopmentDatabase')
$hasLock = $false
try {
    try {
        $hasLock = $lock.WaitOne(0)
    } catch [System.Threading.AbandonedMutexException] {
        $hasLock = $true
    }
    if (-not $hasLock) {
        throw 'Une autre initialisation de la base UltimateTalent est en cours.'
    }

    Push-Location (Join-Path $PSScriptRoot '..')
    try {
        $apiProject = 'src/UltimateTalent.Api/UltimateTalent.Api.csproj'
        $dbProject = 'src/UltimateTalent.Infrastructure/UltimateTalent.Infrastructure.csproj'

        if (-not (Test-Path -LiteralPath '.env')) {
            $passwordBytes = [byte[]]::new(32)
            $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
            try {
                $random.GetBytes($passwordBytes)
            } finally {
                $random.Dispose()
            }
            $password = [BitConverter]::ToString($passwordBytes).Replace('-', '').ToLowerInvariant()
            @('POSTGRES_DB=ultimatetalent', 'POSTGRES_USER=ultimatetalent', "POSTGRES_PASSWORD=$password") |
                Set-Content -LiteralPath '.env' -Encoding Ascii
        }

        $utf8 = [System.Text.UTF8Encoding]::new($false)
        $consoleEncoding = [Console]::OutputEncoding
        try {
            [Console]::OutputEncoding = $utf8
            $composeJson = docker compose config --format json postgres
            if ($LASTEXITCODE -ne 0) { throw 'Impossible de lire la configuration Docker Compose de PostgreSQL.' }
        } finally {
            [Console]::OutputEncoding = $consoleEncoding
        }
        $postgres = ($composeJson -join "`n" | ConvertFrom-Json).services.postgres.environment

        $connection = [System.Data.Common.DbConnectionStringBuilder]::new()
        $connection['Host'] = '127.0.0.1'
        $connection['Port'] = 5432
        $connection['Database'] = $postgres.POSTGRES_DB
        $connection['Username'] = $postgres.POSTGRES_USER
        $connection['Password'] = $postgres.POSTGRES_PASSWORD

        dotnet tool restore
        if ($LASTEXITCODE -ne 0) { throw "Impossible de restaurer l'outil Entity Framework Core." }

        docker compose up --wait --wait-timeout 120 postgres
        if ($LASTEXITCODE -ne 0) { throw "PostgreSQL n'a pas démarré. Vérifiez que Docker Desktop est ouvert." }

        $previousConnection = $env:ConnectionStrings__Default
        try {
            $env:ConnectionStrings__Default = $connection.ConnectionString
            dotnet tool run dotnet-ef database update --project $dbProject --startup-project $apiProject
            if ($LASTEXITCODE -ne 0) { throw "Impossible d'appliquer les migrations PostgreSQL." }
        } finally {
            $env:ConnectionStrings__Default = $previousConnection
        }

        $OutputEncoding = $utf8
        @{ 'ConnectionStrings:Default' = $connection.ConnectionString } | ConvertTo-Json -Compress |
            dotnet user-secrets set --project $apiProject | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Impossible d'enregistrer la connexion dans les User Secrets de l'API." }

        Write-Host "La base PostgreSQL est prête et la connexion de l'API est configurée."
    } finally {
        Pop-Location
    }
} finally {
    if ($hasLock) { $lock.ReleaseMutex() }
    $lock.Dispose()
}
