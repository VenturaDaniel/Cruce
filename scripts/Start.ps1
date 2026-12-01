#Requires -Version 7.0
param([switch]$SkipBuild)

. (Join-Path $PSScriptRoot 'Common.ps1')
Push-Location $CruceRoot
try {
    Assert-CruceTools
    if (-not $SkipBuild) {
        & pnpm --dir $CruceWeb build
        if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de Angular.' }
    }
    if (-not (Test-Path -LiteralPath (Join-Path $CruceRoot 'src/Cruce.Server/wwwroot/index.html'))) {
        throw 'Falta la interfaz compilada. Ejecuta scripts/Setup.ps1.'
    }
    Write-Host 'CRUCE estará en https://localhost:7240/. Mantén la terminal abierta y usa Ctrl+C para detenerlo.'
    & dotnet run --project $CruceProject --configuration Release --launch-profile https
    if ($LASTEXITCODE -ne 0) { throw 'El servidor terminó con error. Revisa el mensaje anterior.' }
} finally { Pop-Location }
