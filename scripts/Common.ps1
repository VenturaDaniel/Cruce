#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$CruceRoot = Split-Path -Parent $PSScriptRoot
$CruceProject = Join-Path $CruceRoot 'src/Cruce.Server/Cruce.Server.csproj'
$CruceWeb = Join-Path $CruceRoot 'src/Cruce.Web'

function Assert-CruceTools {
    foreach ($command in @('dotnet', 'node', 'pnpm')) {
        if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
            throw "Falta $command. Consulta los requisitos del README."
        }
    }
    $sdkVersion = & dotnet --version
    if ($LASTEXITCODE -ne 0 -or $sdkVersion -notmatch '^10\.') {
        throw 'Instala un SDK estable de .NET 10.'
    }
    $nodeVersion = [version]((& node --version).Trim().TrimStart('v'))
    if ($LASTEXITCODE -ne 0 -or $nodeVersion.Major -ne 24 -or $nodeVersion -lt [version]'24.15.0') {
        throw 'Usa Node.js 24.15.0 o posterior de la rama 24.'
    }
    $pnpmVersion = (& pnpm --version).Trim()
    if ($LASTEXITCODE -ne 0 -or $pnpmVersion -ne '11.25.0') {
        throw 'Instala pnpm 11.25.0 con npm install --global pnpm@11.25.0.'
    }
}
