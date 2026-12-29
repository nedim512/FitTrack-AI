param([switch]$DatabaseOnly)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
$settingsFolder = Join-Path $env:LOCALAPPDATA 'FitTrackAI'
New-Item -ItemType Directory -Force -Path $settingsFolder | Out-Null
$settingsPath = Join-Path $settingsFolder 'database.local.json'
$legacyPath = Join-Path $workspace 'database.local.json'
if (!(Test-Path -LiteralPath $settingsPath) -and (Test-Path -LiteralPath $legacyPath)) {
    Copy-Item -LiteralPath $legacyPath -Destination $settingsPath
}
if (!(Test-Path -LiteralPath $settingsPath)) {
    $volumes = docker volume ls --format '{{.Name}}'
    if ($LASTEXITCODE -ne 0) { throw 'Docker Desktop çalışmalıdır.' }
    if ($volumes -contains 'fittrack-postgres-data') { throw 'Mevcut PostgreSQL verileri için database.local.json yedeğini geri yükleyin.' }
    $bytes = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
    @{ Password = [Convert]::ToHexString($bytes) } | ConvertTo-Json | Set-Content -LiteralPath $settingsPath
}
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$previousPassword = $env:POSTGRES_PASSWORD
$previousStandard = $env:FITTRACK_STANDARD_CONNECTION
$previousDemo = $env:FITTRACK_DEMO_CONNECTION
$env:POSTGRES_PASSWORD = $settings.Password
try {
    docker container inspect fittrack-postgres *> $null
    if ($LASTEXITCODE -ne 0) {
        docker run -d --name fittrack-postgres -p 127.0.0.1:15432:5432 -e POSTGRES_PASSWORD -v fittrack-postgres-data:/var/lib/postgresql/data postgres:17
        if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL konteyneri başlatılamadı.' }
    } else {
        docker start fittrack-postgres | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL konteyneri başlatılamadı.' }
    }
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        docker exec fittrack-postgres pg_isready -h 127.0.0.1 -U postgres *> $null
        if ($LASTEXITCODE -eq 0) { $ready = $true; break }
        Start-Sleep -Seconds 1
    }
    if (!$ready) { throw 'PostgreSQL hazır duruma geçemedi.' }
    foreach ($database in @('fittrack_standard', 'fittrack_demo')) {
        $exists = docker exec fittrack-postgres psql -U postgres -tAc "SELECT 1 FROM pg_database WHERE datname='$database'"
        if ($LASTEXITCODE -ne 0) { throw 'Veritabanı kontrolü başarısız.' }
        if (("$exists").Trim() -ne '1') {
            docker exec fittrack-postgres createdb -U postgres $database
            if ($LASTEXITCODE -ne 0) { throw 'Veritabanı oluşturulamadı.' }
        }
    }
    $env:FITTRACK_STANDARD_CONNECTION = "Host=localhost;Port=15432;Database=fittrack_standard;Username=postgres;Password=$($settings.Password)"
    $env:FITTRACK_DEMO_CONNECTION = "Host=localhost;Port=15432;Database=fittrack_demo;Username=postgres;Password=$($settings.Password)"
    if ($DatabaseOnly) {
        dotnet run --project (Join-Path $workspace 'checks/FitTrack.Checks')
        if ($LASTEXITCODE -ne 0) { throw 'Veritabanı doğrulaması başarısız.' }
    } else {
        dotnet run --project (Join-Path $workspace 'src/FitTrack.Desktop')
    }
} finally {
    $env:POSTGRES_PASSWORD = $previousPassword
    $env:FITTRACK_STANDARD_CONNECTION = $previousStandard
    $env:FITTRACK_DEMO_CONNECTION = $previousDemo
}

