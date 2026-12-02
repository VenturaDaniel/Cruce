#Requires -Version 7.0
. (Join-Path $PSScriptRoot 'Common.ps1')
Push-Location $CruceRoot
try {
    & dotnet test (Join-Path $CruceRoot 'tests/Cruce.Tests/Cruce.Tests.csproj') --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas de CRUCE.' }
} finally { Pop-Location }
