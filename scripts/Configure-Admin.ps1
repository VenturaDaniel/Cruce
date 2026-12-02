#Requires -Version 7.0
param([Parameter(Mandatory)][string]$Subject, [Parameter(Mandatory)][string]$Issuer)
. (Join-Path $PSScriptRoot 'Common.ps1')
if (-not $Issuer.StartsWith('https://') -or [string]::IsNullOrWhiteSpace($Subject)) { throw 'Indica el identificador y emisor exactos de Auth0.' }
@{ 'Bootstrap:AdminSubject' = $Subject; 'Bootstrap:AdminIssuer' = $Issuer.TrimEnd('/') + '/' } |
    ConvertTo-Json -Compress | & dotnet user-secrets set --project $CruceProject | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'No se pudo configurar el administrador.' }
Write-Host 'Administrador inicial configurado. Reinicia CRUCE y entra con esa identidad.'
