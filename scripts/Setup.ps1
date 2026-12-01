#Requires -Version 7.0
param([switch]$TrustCertificate)

. (Join-Path $PSScriptRoot 'Common.ps1')
Push-Location $CruceRoot
try {
    Assert-CruceTools
    & pnpm --dir $CruceWeb install --frozen-lockfile
    if ($LASTEXITCODE -ne 0) { throw 'Falló la instalación de dependencias de Angular.' }
    & dotnet restore $CruceProject
    if ($LASTEXITCODE -ne 0) { throw 'Falló la restauración de dependencias de .NET.' }
    & pnpm --dir $CruceWeb build
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de Angular.' }
    & dotnet build $CruceProject --configuration Release --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de ASP.NET Core.' }
    if ($TrustCertificate) {
        & dotnet dev-certs https --trust
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo confiar en el certificado de desarrollo.' }
    }
    Write-Host 'Proyecto preparado. Ejecuta pwsh -File ./scripts/Start.ps1 para abrir CRUCE.'
} finally { Pop-Location }
