#Requires -Version 7.0
. (Join-Path $PSScriptRoot 'Common.ps1')
Push-Location $CruceRoot
try {
    & dotnet run --project $CruceProject --configuration Release --launch-profile https -- --migrate
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración de PostgreSQL.' }
} finally { Pop-Location }
