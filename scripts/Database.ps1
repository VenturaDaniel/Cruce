#Requires -Version 7.0
. (Join-Path $PSScriptRoot 'Common.ps1')
Push-Location $CruceRoot
try {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { throw 'Instala Docker Desktop para la base de desarrollo.' }
    $container = & docker ps -a --filter 'name=^cruce-postgres$' --format '{{.Names}}'
    if ($LASTEXITCODE -ne 0) { throw 'Abre Docker Desktop antes de continuar.' }
    if ($container) {
        & docker start cruce-postgres | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo iniciar PostgreSQL.' }
        $containerEnv = (& docker inspect cruce-postgres --format '{{json .Config.Env}}') | ConvertFrom-Json
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo leer la configuración local de PostgreSQL.' }
        $passwordEntry = $containerEnv | Where-Object { $_.StartsWith('POSTGRES_PASSWORD=') } | Select-Object -First 1
        if (-not $passwordEntry) { throw 'Configura ConnectionStrings:Cruce manualmente; el contenedor no usa el formato esperado.' }
        $localPassword = $passwordEntry.Substring('POSTGRES_PASSWORD='.Length)
        @{ 'ConnectionStrings:Cruce' = "Host=localhost;Port=15432;Database=cruce;Username=cruce;Password=$localPassword" } |
            ConvertTo-Json -Compress | & dotnet user-secrets set --project $CruceProject | Out-Null
        $localPassword = $null
        $passwordEntry = $null
        $containerEnv = $null
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo guardar la conexión local.' }
        Write-Host 'PostgreSQL iniciado. Se conservan sus datos y credenciales locales.'
    } else {
        $existingVolume = & docker volume ls --filter 'name=^cruce-postgres-data$' --format '{{.Name}}'
        if ($existingVolume) { throw 'Existe el volumen cruce-postgres-data sin contenedor. Recupera sus credenciales y recrea el contenedor; no se sobrescriben los datos.' }
        $password = [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
        $previousPassword = $env:POSTGRES_PASSWORD
        $env:POSTGRES_PASSWORD = $password
        try {
            & docker run --detach --name cruce-postgres --publish 127.0.0.1:15432:5432 --env POSTGRES_USER=cruce --env POSTGRES_DB=cruce --env POSTGRES_PASSWORD --volume cruce-postgres-data:/var/lib/postgresql postgres:18-alpine | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'No se pudo crear PostgreSQL. Revisa Docker y el puerto 15432.' }
            @{ 'ConnectionStrings:Cruce' = "Host=localhost;Port=15432;Database=cruce;Username=cruce;Password=$password" } |
                ConvertTo-Json -Compress | & dotnet user-secrets set --project $CruceProject | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'No se pudo guardar la conexión de PostgreSQL.' }
        } finally {
            if ($null -eq $previousPassword) { Remove-Item Env:POSTGRES_PASSWORD -ErrorAction SilentlyContinue }
            else { $env:POSTGRES_PASSWORD = $previousPassword }
            $previousPassword = $null
            $password = $null
        }
    }
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        & docker exec cruce-postgres pg_isready -U cruce -d cruce *> $null
        if ($LASTEXITCODE -eq 0) { $ready = $true; break }
        Start-Sleep -Milliseconds 500
    }
    if (-not $ready) { throw 'PostgreSQL no respondió a tiempo.' }
    Write-Host 'PostgreSQL disponible en localhost:15432. Ejecuta scripts/Migrate.ps1.'
} finally { Pop-Location }
