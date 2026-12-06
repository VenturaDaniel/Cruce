#Requires -Version 7.0
param([switch]$Proposals)
. (Join-Path $PSScriptRoot 'Common.ps1')
Push-Location $CruceRoot
try {
    $operation = if ($Proposals) { '--seed-demo-proposals' } else { '--seed-demo' }
    & dotnet run --project $CruceProject --configuration Release --launch-profile https -- $operation
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo crear la demostración.' }
} finally { Pop-Location }
